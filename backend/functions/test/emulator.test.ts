// Integration tests against the Firebase Emulator Suite (auth, firestore, functions).
// Run with: npm run test:emulator   (skipped when the emulators are not running)
import { test } from "node:test";
import assert from "node:assert/strict";
import { initializeApp, deleteApp, FirebaseApp } from "firebase/app";
import { getAuth, connectAuthEmulator, signInAnonymously } from "firebase/auth";
import { getFunctions, connectFunctionsEmulator, httpsCallable } from "firebase/functions";
import { getFirestore, connectFirestoreEmulator, doc, getDoc, setDoc, updateDoc } from "firebase/firestore";

const running = !!process.env.FIRESTORE_EMULATOR_HOST;
const PROJECT = "demo-partyroyale";

async function client(name: string) {
  const app: FirebaseApp = initializeApp({ projectId: PROJECT, apiKey: "demo-key", authDomain: `${PROJECT}.firebaseapp.com` }, name);
  const auth = getAuth(app);
  connectAuthEmulator(auth, "http://127.0.0.1:9099", { disableWarnings: true });
  const fns = getFunctions(app, "asia-south1");
  connectFunctionsEmulator(fns, "127.0.0.1", 5001);
  const db = getFirestore(app);
  connectFirestoreEmulator(db, "127.0.0.1", 8080);
  const cred = await signInAnonymously(auth);
  const call = async (fn: string, data: unknown = {}) => (await httpsCallable(fns, fn)(data)).data as any;
  return { app, db, uid: cred.user.uid, call };
}

test("callables own the economy; rules block client writes", { skip: !running }, async () => {
  const a = await client("a");
  const b = await client("b");
  try {
    const boot = await a.call("bootstrapProfile");
    assert.equal(boot.profile.coins, 300);
    assert.match(boot.profile.friendCode, /^[A-Z0-9]{6}$/);

    const daily = await a.call("claimDaily");
    assert.equal(daily.result.coins, 50);
    await assert.rejects(a.call("claimDaily"), /Already claimed/);

    const buy = await a.call("buyItem", { kind: "skin", id: "lal" });
    assert.equal(buy.profile.coins, 150);
    assert.equal(buy.profile.skin, "lal");

    const m = await a.call("submitMatchResult", { placement: 1, roundWins: 2, itemsCollected: 5, roundsPlayed: 3 });
    assert.equal(m.result.coins, 180);
    assert.equal(m.profile.coins, 330);
    assert.equal(m.profile.recentMatches, undefined, "rate-limit bookkeeping is not sent to clients");
    await assert.rejects(a.call("submitMatchResult", { placement: 1, roundWins: 9, itemsCollected: 0, roundsPlayed: 3 }), /Impossible/);

    // Rules: read own, not others; never write.
    const own = await getDoc(doc(a.db, "users", a.uid));
    assert.equal(own.get("coins"), 330);
    await assert.rejects(updateDoc(doc(a.db, "users", a.uid), { coins: 999999 }));
    await assert.rejects(setDoc(doc(a.db, "users", a.uid, "friends", "x"), { name: "x" }));
    const bBoot = await b.call("bootstrapProfile");
    await assert.rejects(getDoc(doc(a.db, "users", b.uid)));

    // Friends by code, both directions.
    const f = await a.call("createFriend", { code: bBoot.profile.friendCode });
    assert.equal(f.friendUid, b.uid);
    assert.ok((await getDoc(doc(b.db, "users", b.uid, "friends", a.uid))).exists());
    await assert.rejects(a.call("createFriend", { code: bBoot.profile.friendCode }), /Already/);

    // Purchases: verified once per token; real Google verification is skipped in the emulator ("test-" tokens).
    await assert.rejects(a.call("verifyPurchase", { productId: "gems_20", purchaseToken: "real-looking-token" }), /verified/);
    const gemsBefore = (await a.call("bootstrapProfile")).profile.gems;
    const bought = await a.call("verifyPurchase", { productId: "gems_20", purchaseToken: "test-token-0001" });
    assert.equal(bought.profile.gems, gemsBefore + 20);
    await assert.rejects(a.call("verifyPurchase", { productId: "gems_20", purchaseToken: "test-token-0001" }), /already redeemed/);
    const prem = await a.call("verifyPurchase", { productId: "premium_pass_s1", purchaseToken: "test-token-0002" });
    assert.equal(prem.profile.premiumPass, true);

    // Ad bonus after a match, spin and bundle through the callables.
    const dbl = await a.call("doubleMatchReward");
    assert.equal(dbl.result.coins, 180);
    await assert.rejects(a.call("doubleMatchReward"), /Nothing/);
    const sp = await a.call("spin");
    assert.ok(sp.result.reward);
    await assert.rejects(a.call("buyBundle", { id: "starter" }), /Not enough coins/);

    // Account deletion removes data.
    await b.call("deleteAccount");
    assert.equal((await getDoc(doc(a.db, "users", a.uid, "friends", b.uid))).exists(), false);
  } finally {
    await deleteApp(a.app);
    await deleteApp(b.app);
  }
});
