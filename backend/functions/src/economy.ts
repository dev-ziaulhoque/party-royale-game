/**
 * Pure economy rules shared by the callable functions. They mirror the Unity client's Core
 * (EconomyRules.cs / LocalEconomyService.cs) and read the numbers from economy.json, which is exported
 * from Assets/_Project/Config/EconomyConfig.asset (menu PartyRoyale/Build/Export Economy JSON), so the
 * client and server never drift.
 */
import economyJson from "./economy.json";

export type RewardKind = 0 | 1 | 2 | 3; // Coins, Gems, Skin, Trail (C# RewardKind order)
export interface Reward { kind: RewardKind; amount: number; itemId: string }
export interface Cosmetic { id: string; displayName: string; colorHex: string; price: number }
export interface SpinPrize { kind: RewardKind; amount: number; itemId: string; weight: number }
export interface BundleDef { id: string; titleKey: string; skinId: string; trailId: string; price: number; endDate: string }
export interface IapProductDef { id: string; gems: number; premiumPass: boolean }
export interface QuestDef { id: string; titleKey: string; type: 0 | 1 | 2; target: number; rewardCoins: number }

export interface EconomyConfig {
  startCoins: number; startGems: number; startXp: number;
  matchPlacementCoins: number[]; roundWinCoins: number;
  xpForFirstPlace: number; xpLostPerPlace: number; xpMinimum: number; xpPerLevel: number; gemsForMatchWin: number;
  dailyRewards: number[]; adRewardCoins: number; adDailyCap: number;
  questsResetDaily: boolean; quests: QuestDef[];
  skins: Cosmetic[]; trails: Cosmetic[]; gemPacks: number[];
  premiumPassGems: number; passTiers: { free: Reward; premium: Reward }[];
  spinDuplicateCoins: number; spinTable: SpinPrize[]; bundles: BundleDef[]; iapProducts: IapProductDef[];
}

export const config: EconomyConfig = economyJson as unknown as EconomyConfig;

/** Server-side limits (Build Guide section 9: sanity caps and per-hour rate limit). */
export const limits = {
  maxRoundsPerMatch: 3,
  maxItemsPerMatch: 60,
  maxMatchesPerHour: 30,
  minSecondsBetweenMatches: 20,
  timeZone: "Asia/Dhaka",
};

/** Player document (users/{uid}). Field names match the client's PlayerProfile. */
export interface Profile {
  name: string;
  coins: number; gems: number; xp: number;
  skin: string; trail: string;
  ownedSkins: string[]; ownedTrails: string[];
  claimedPass: string[]; premiumPass: boolean;
  dailyCount: number; lastDailyDate: string;
  matchesPlayed: number; roundsWon: number; itemsCollected: number;
  questDate: string; questMatches: number; questRoundsWon: number; questItems: number; claimedQuests: string[];
  adsWatchedToday: number; adsDate: string;
  lastMatchCoins: number; lastMatchDoubled: boolean; ownedBundles: string[];
  friendCode: string;
  recentMatches: number[]; // epoch ms of recent submitted matches (rate limit)
  createdAt: number;
}

export function newProfile(friendCode: string, now: number): Profile {
  const skin = config.skins[0].id;
  const trail = config.trails[0].id;
  return {
    name: "Player",
    coins: config.startCoins, gems: config.startGems, xp: config.startXp,
    skin, trail, ownedSkins: [skin], ownedTrails: [trail],
    claimedPass: [], premiumPass: false,
    dailyCount: 0, lastDailyDate: "",
    matchesPlayed: 0, roundsWon: 0, itemsCollected: 0,
    questDate: "", questMatches: 0, questRoundsWon: 0, questItems: 0, claimedQuests: [],
    adsWatchedToday: 0, adsDate: "",
    lastMatchCoins: 0, lastMatchDoubled: true, ownedBundles: [],
    friendCode, recentMatches: [], createdAt: now,
  };
}

export const levelFor = (xp: number): number => Math.floor(Math.max(0, xp) / config.xpPerLevel) + 1;

/** yyyy-MM-dd in the game's time zone. */
export function dayKey(now: number, timeZone = limits.timeZone): string {
  return new Intl.DateTimeFormat("en-CA", { timeZone, year: "numeric", month: "2-digit", day: "2-digit" }).format(new Date(now));
}

/** ISO-like week id (yyyy-Www) of the Monday-based week in the game's time zone. */
export function weekId(now: number, timeZone = limits.timeZone): string {
  const [y, m, d] = dayKey(now, timeZone).split("-").map(Number);
  const date = new Date(Date.UTC(y, m - 1, d));
  const dayNum = date.getUTCDay() || 7; // Monday = 1 ... Sunday = 7
  date.setUTCDate(date.getUTCDate() + 4 - dayNum); // Thursday decides the ISO year
  const yearStart = new Date(Date.UTC(date.getUTCFullYear(), 0, 1));
  const week = Math.ceil(((date.getTime() - yearStart.getTime()) / 86400000 + 1) / 7);
  return `${date.getUTCFullYear()}-W${String(week).padStart(2, "0")}`;
}

export interface MatchInput { placement: number; roundWins: number; itemsCollected: number; roundsPlayed: number }

export class EconomyError extends Error {
  constructor(public readonly code: string, message: string) { super(message); }
}

export function validateMatch(i: MatchInput): void {
  const ok = Number.isInteger(i.placement) && Number.isInteger(i.roundWins) && Number.isInteger(i.itemsCollected) && Number.isInteger(i.roundsPlayed)
    && i.placement >= 1 && i.placement <= config.matchPlacementCoins.length
    && i.roundsPlayed >= 1 && i.roundsPlayed <= limits.maxRoundsPerMatch
    && i.roundWins >= 0 && i.roundWins <= i.roundsPlayed
    && i.itemsCollected >= 0 && i.itemsCollected <= limits.maxItemsPerMatch;
  if (!ok) throw new EconomyError("invalid-argument", "Impossible match result");
}

export function matchReward(placement: number, roundWins: number): { coins: number; xp: number; gems: number } {
  const idx = Math.min(config.matchPlacementCoins.length - 1, placement - 1);
  return {
    coins: config.matchPlacementCoins[idx] + Math.max(0, roundWins) * config.roundWinCoins,
    xp: Math.max(config.xpMinimum, config.xpForFirstPlace - (placement - 1) * config.xpLostPerPlace),
    gems: placement === 1 ? config.gemsForMatchWin : 0,
  };
}

function rollQuests(p: Profile, today: string): void {
  if (!config.questsResetDaily || p.questDate === today) return;
  p.questDate = today;
  p.questMatches = 0; p.questRoundsWon = 0; p.questItems = 0;
  p.claimedQuests = [];
}

/** Applies a match to the profile (rate limit, rewards, stats, quests). Returns the reward. */
export function applyMatch(p: Profile, i: MatchInput, now: number) {
  validateMatch(i);
  const hourAgo = now - 3600_000;
  p.recentMatches = (p.recentMatches ?? []).filter((t) => t > hourAgo);
  const last = p.recentMatches.length ? Math.max(...p.recentMatches) : 0;
  if (p.recentMatches.length >= limits.maxMatchesPerHour || now - last < limits.minSecondsBetweenMatches * 1000)
    throw new EconomyError("resource-exhausted", "Too many matches");
  p.recentMatches.push(now);

  const r = matchReward(i.placement, i.roundWins);
  const levelBefore = levelFor(p.xp);
  p.coins += r.coins; p.gems += r.gems; p.xp += r.xp;
  p.matchesPlayed++; p.roundsWon += i.roundWins; p.itemsCollected += i.itemsCollected;
  p.lastMatchCoins = r.coins; p.lastMatchDoubled = false;
  rollQuests(p, dayKey(now));
  p.questMatches++; p.questRoundsWon += i.roundWins; p.questItems += i.itemsCollected;
  return { ...r, levelBefore, levelAfter: levelFor(p.xp) };
}

export function claimDaily(p: Profile, now: number): number {
  const today = dayKey(now);
  if (p.lastDailyDate === today) throw new EconomyError("failed-precondition", "Already claimed today");
  const coins = config.dailyRewards[p.dailyCount % config.dailyRewards.length];
  p.coins += coins; p.dailyCount++; p.lastDailyDate = today;
  return coins;
}

export function questProgress(p: Profile, q: QuestDef, now: number): number {
  if (config.questsResetDaily && p.questDate !== dayKey(now)) return 0;
  return q.type === 0 ? p.questMatches : q.type === 1 ? p.questRoundsWon : p.questItems;
}

export function claimQuest(p: Profile, questId: string, now: number): number {
  const q = config.quests.find((x) => x.id === questId);
  if (!q) throw new EconomyError("not-found", "Unknown quest");
  rollQuests(p, dayKey(now));
  if (p.claimedQuests.includes(questId)) throw new EconomyError("failed-precondition", "Already claimed");
  if (questProgress(p, q, now) < q.target) throw new EconomyError("failed-precondition", "Quest not done");
  p.claimedQuests.push(questId);
  p.coins += q.rewardCoins;
  return q.rewardCoins;
}

export function grantAd(p: Profile, now: number): number {
  const today = dayKey(now);
  if (p.adsDate !== today) { p.adsDate = today; p.adsWatchedToday = 0; }
  if (p.adsWatchedToday >= config.adDailyCap) throw new EconomyError("resource-exhausted", "Daily ad cap reached");
  p.adsWatchedToday++;
  p.coins += config.adRewardCoins;
  return config.adRewardCoins;
}

function useAdSlot(p: Profile, now: number): void {
  const today = dayKey(now);
  if (p.adsDate !== today) { p.adsDate = today; p.adsWatchedToday = 0; }
  if (p.adsWatchedToday >= config.adDailyCap) throw new EconomyError("resource-exhausted", "Daily ad cap reached");
  p.adsWatchedToday++;
}

/** Rewarded-ad bonus: the last match's coins again, once. Uses a daily ad slot. */
export function doubleMatchReward(p: Profile, now: number): number {
  if (p.lastMatchCoins <= 0 || p.lastMatchDoubled) throw new EconomyError("failed-precondition", "Nothing to double");
  useAdSlot(p, now);
  p.lastMatchDoubled = true;
  p.coins += p.lastMatchCoins;
  return p.lastMatchCoins;
}

export function pickSpinPrize(roll: number): SpinPrize {
  const total = config.spinTable.reduce((a, x) => a + Math.max(0, x.weight), 0);
  const target = Math.min(Math.max(roll, 0), 0.999999) * total;
  let acc = 0;
  for (const prize of config.spinTable) {
    acc += Math.max(0, prize.weight);
    if (target < acc) return prize;
  }
  return config.spinTable[config.spinTable.length - 1];
}

/** Free spin after a rewarded ad. Uses a daily ad slot; duplicates turn into coins. */
export function spin(p: Profile, now: number, roll: number = Math.random()): Reward {
  const prize = pickSpinPrize(roll);
  useAdSlot(p, now);
  let reward: Reward = { kind: prize.kind, amount: prize.amount, itemId: prize.itemId };
  const dup = (prize.kind === 2 && p.ownedSkins.includes(prize.itemId)) || (prize.kind === 3 && p.ownedTrails.includes(prize.itemId));
  if (dup) reward = { kind: 0, amount: config.spinDuplicateCoins, itemId: "" };
  grant(p, reward);
  return reward;
}

export function buyBundle(p: Profile, id: string, now: number): number {
  const b = config.bundles.find((x) => x.id === id);
  if (!b) throw new EconomyError("not-found", "Unknown bundle");
  if (p.ownedBundles.includes(id)) throw new EconomyError("already-exists", "Already owned");
  if (dayKey(now) > b.endDate) throw new EconomyError("failed-precondition", "Bundle expired");
  if (p.coins < b.price) throw new EconomyError("failed-precondition", "Not enough coins");
  p.coins -= b.price;
  p.ownedBundles.push(id);
  grant(p, { kind: 2, amount: 0, itemId: b.skinId });
  grant(p, { kind: 3, amount: 0, itemId: b.trailId });
  p.skin = b.skinId; p.trail = b.trailId;
  return b.price;
}

/** Grants a verified Google Play purchase (gems or the premium pass). */
export function grantPurchase(p: Profile, productId: string): { gems: number; premium: boolean } {
  const prod = config.iapProducts.find((x) => x.id === productId);
  if (!prod) throw new EconomyError("not-found", "Unknown product");
  p.gems += prod.gems;
  if (prod.premiumPass) p.premiumPass = true;
  return { gems: prod.gems, premium: prod.premiumPass };
}

const catalog = (kind: "skin" | "trail") => (kind === "skin" ? config.skins : config.trails);
const owned = (p: Profile, kind: "skin" | "trail") => (kind === "skin" ? p.ownedSkins : p.ownedTrails);

export function buyItem(p: Profile, kind: "skin" | "trail", id: string): number {
  const item = catalog(kind).find((x) => x.id === id);
  if (!item) throw new EconomyError("not-found", "Unknown item");
  if (owned(p, kind).includes(id)) throw new EconomyError("already-exists", "Already owned");
  if (p.coins < item.price) throw new EconomyError("failed-precondition", "Not enough coins");
  p.coins -= item.price;
  owned(p, kind).push(id);
  if (kind === "skin") p.skin = id; else p.trail = id;
  return item.price;
}

export function equipItem(p: Profile, kind: "skin" | "trail", id: string): void {
  if (!catalog(kind).some((x) => x.id === id)) throw new EconomyError("not-found", "Unknown item");
  if (!owned(p, kind).includes(id)) throw new EconomyError("failed-precondition", "Not owned");
  if (kind === "skin") p.skin = id; else p.trail = id;
}

export function grant(p: Profile, r: Reward): void {
  switch (r.kind) {
    case 0: p.coins += r.amount; break;
    case 1: p.gems += r.amount; break;
    case 2: if (!p.ownedSkins.includes(r.itemId)) p.ownedSkins.push(r.itemId); break;
    case 3: if (!p.ownedTrails.includes(r.itemId)) p.ownedTrails.push(r.itemId); break;
  }
}

export function claimPassTier(p: Profile, tier: number, premium: boolean): Reward {
  if (!Number.isInteger(tier) || tier < 1 || tier > config.passTiers.length) throw new EconomyError("invalid-argument", "Bad tier");
  const key = (premium ? "p" : "f") + tier;
  if (p.claimedPass.includes(key)) throw new EconomyError("failed-precondition", "Already claimed");
  if (levelFor(p.xp) < tier) throw new EconomyError("failed-precondition", "Level too low");
  if (premium && !p.premiumPass) throw new EconomyError("permission-denied", "Premium required");
  const r = premium ? config.passTiers[tier - 1].premium : config.passTiers[tier - 1].free;
  p.claimedPass.push(key);
  grant(p, r);
  return r;
}

export function unlockPremium(p: Profile): void {
  if (p.premiumPass) throw new EconomyError("already-exists", "Already premium");
  if (p.gems < config.premiumPassGems) throw new EconomyError("failed-precondition", "Not enough gems");
  p.gems -= config.premiumPassGems;
  p.premiumPass = true;
}

export const FRIEND_CODE_ALPHABET = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
export const isFriendCode = (c: unknown): c is string => typeof c === "string" && /^[A-Z0-9]{6}$/.test(c);
export function randomFriendCode(rand: () => number = Math.random): string {
  let s = "";
  for (let i = 0; i < 6; i++) s += FRIEND_CODE_ALPHABET[Math.floor(rand() * FRIEND_CODE_ALPHABET.length)];
  return s;
}
