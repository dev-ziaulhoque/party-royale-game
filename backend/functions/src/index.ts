/**
 * Party Royale Cloud Functions (callable). The server owns coins, gems, XP and inventory:
 * clients can read their own documents but every change goes through these functions
 * (Build Guide section 9). App Check is enforced outside the emulator.
 */
import { initializeApp } from "firebase-admin/app";
import { getAuth } from "firebase-admin/auth";
import { FieldValue, getFirestore, Transaction, DocumentReference } from "firebase-admin/firestore";
import { CallableRequest, HttpsError, onCall } from "firebase-functions/v2/https";
import * as eco from "./economy";

initializeApp();
const db = getFirestore();

const isEmulator = process.env.FUNCTIONS_EMULATOR === "true";
const opts = { enforceAppCheck: !isEmulator, region: "asia-south1" };

type Code = ConstructorParameters<typeof HttpsError>[0];

function uidOf(req: CallableRequest): string {
  if (!req.auth?.uid) throw new HttpsError("unauthenticated", "Sign in first");
  return req.auth.uid;
}

const userRef = (uid: string) => db.collection("users").doc(uid);

/** Reads (or creates) the profile inside a transaction. Must be called before any write in the transaction. */
async function loadProfile(tx: Transaction, uid: string, now: number): Promise<{ ref: DocumentReference; p: eco.Profile; created: boolean }> {
  const ref = userRef(uid);
  const snap = await tx.get(ref);
  if (snap.exists) return { ref, p: snap.data() as eco.Profile, created: false };
  // New player: pick an unused friend code.
  for (let attempt = 0; attempt < 5; attempt++) {
    const code = eco.randomFriendCode();
    const codeSnap = await tx.get(db.collection("friendCodes").doc(code));
    if (!codeSnap.exists) {
      tx.set(db.collection("friendCodes").doc(code), { uid });
      return { ref, p: eco.newProfile(code, now), created: true };
    }
  }
  throw new HttpsError("internal", "Could not allocate a friend code");
}

/** Runs an economy change atomically and returns { ...result, profile }. */
async function mutate<T>(uid: string, change: (p: eco.Profile, now: number, tx: Transaction) => T | Promise<T>) {
  try {
    return await db.runTransaction(async (tx) => {
      const now = Date.now();
      const { ref, p } = await loadProfile(tx, uid, now);
      const result = await change(p, now, tx);
      tx.set(ref, p);
      return { result, profile: publicProfile(p) };
    });
  } catch (e) {
    if (e instanceof eco.EconomyError) throw new HttpsError(e.code as Code, e.message);
    throw e;
  }
}

/** Fields the client sees (drops the rate-limit bookkeeping). */
function publicProfile(p: eco.Profile) {
  const { recentMatches, ...rest } = p;
  void recentMatches;
  return rest;
}

const kindOf = (k: unknown): "skin" | "trail" => {
  if (k === "skin" || k === "trail") return k;
  throw new HttpsError("invalid-argument", "kind must be skin or trail");
};

/** Creates the profile on first sign-in and returns it. */
export const bootstrapProfile = onCall(opts, (req) => mutate(uidOf(req), () => true));

export const submitMatchResult = onCall(opts, (req) => {
  const d = req.data ?? {};
  const input: eco.MatchInput = {
    placement: d.placement, roundWins: d.roundWins, itemsCollected: d.itemsCollected, roundsPlayed: d.roundsPlayed,
  };
  const uid = uidOf(req);
  return mutate(uid, (p, now, tx) => {
    const r = eco.applyMatch(p, input, now);
    // Weekly leaderboard: placement points (1st = 8 ... 8th = 1).
    const board = db.collection("leaderboards").doc(eco.weekId(now)).collection("scores").doc(uid);
    tx.set(board, { name: p.name, score: FieldValue.increment(9 - input.placement), updatedAt: now }, { merge: true });
    return r;
  });
});

export const claimDaily = onCall(opts, (req) => mutate(uidOf(req), (p, now) => ({ coins: eco.claimDaily(p, now) })));

export const claimQuest = onCall(opts, (req) =>
  mutate(uidOf(req), (p, now) => ({ coins: eco.claimQuest(p, String(req.data?.questId ?? ""), now) })));

/**
 * Rewarded-ad coins with the daily cap. Phase 7 note: production should confirm the reward with
 * AdMob server-side verification (SSV) before granting.
 */
export const grantAdReward = onCall(opts, (req) => mutate(uidOf(req), (p, now) => ({ coins: eco.grantAd(p, now) })));

export const buyItem = onCall(opts, (req) =>
  mutate(uidOf(req), (p) => ({ price: eco.buyItem(p, kindOf(req.data?.kind), String(req.data?.id ?? "")) })));

export const equipItem = onCall(opts, (req) =>
  mutate(uidOf(req), (p) => { eco.equipItem(p, kindOf(req.data?.kind), String(req.data?.id ?? "")); return true; }));

export const claimPassTier = onCall(opts, (req) =>
  mutate(uidOf(req), (p) => ({ reward: eco.claimPassTier(p, Number(req.data?.tier), req.data?.premium === true) })));

export const unlockPremiumPass = onCall(opts, (req) => mutate(uidOf(req), (p) => { eco.unlockPremium(p); return true; }));

export const setName = onCall(opts, (req) => {
  const name = String(req.data?.name ?? "").trim();
  if (name.length < 1 || name.length > 16) throw new HttpsError("invalid-argument", "Name must be 1-16 characters");
  return mutate(uidOf(req), (p) => { p.name = name; return true; });
});

/** Adds a friend by code (both directions). */
export const createFriend = onCall(opts, async (req) => {
  const uid = uidOf(req);
  const code = String(req.data?.code ?? "").trim().toUpperCase();
  if (!eco.isFriendCode(code)) throw new HttpsError("invalid-argument", "Enter a 6-character friend code");
  return db.runTransaction(async (tx) => {
    const now = Date.now();
    const codeSnap = await tx.get(db.collection("friendCodes").doc(code));
    if (!codeSnap.exists) throw new HttpsError("not-found", "No player with that code");
    const friendUid = codeSnap.get("uid") as string;
    if (friendUid === uid) throw new HttpsError("invalid-argument", "That is your own code");
    const me = await tx.get(userRef(uid));
    const them = await tx.get(userRef(friendUid));
    if (!me.exists || !them.exists) throw new HttpsError("failed-precondition", "Profile missing");
    const mine = userRef(uid).collection("friends").doc(friendUid);
    if ((await tx.get(mine)).exists) throw new HttpsError("already-exists", "Already in your list");
    tx.set(mine, { name: them.get("name"), friendCode: code, addedAt: now });
    tx.set(userRef(friendUid).collection("friends").doc(uid), { name: me.get("name"), friendCode: me.get("friendCode"), addedAt: now });
    return { friendUid, name: them.get("name") };
  });
});

/**
 * Google Play purchase verification. Stub until Phase 7, which verifies the purchase token with the
 * Google Play Developer API and grants gems / premium exactly once.
 */
export const verifyPurchase = onCall(opts, (req) => {
  uidOf(req);
  throw new HttpsError("unimplemented", "Purchases are verified from Phase 7");
});

/** Deletes the player's data and auth account (Play policy: in-app account deletion). */
export const deleteAccount = onCall(opts, async (req) => {
  const uid = uidOf(req);
  const ref = userRef(uid);
  const snap = await ref.get();
  const friends = await ref.collection("friends").get();
  const batch = db.batch();
  friends.forEach((f) => {
    batch.delete(f.ref);
    batch.delete(userRef(f.id).collection("friends").doc(uid));
  });
  if (snap.exists && snap.get("friendCode")) batch.delete(db.collection("friendCodes").doc(snap.get("friendCode")));
  batch.delete(db.collection("leaderboards").doc(eco.weekId(Date.now())).collection("scores").doc(uid));
  batch.delete(ref);
  await batch.commit();
  await getAuth().deleteUser(uid);
  return { deleted: true };
});
