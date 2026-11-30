// Unit tests for the server economy rules (no emulator needed): node --test
import { test } from "node:test";
import assert from "node:assert/strict";
import * as eco from "../src/economy";

const T0 = Date.UTC(2026, 10, 30, 6, 0, 0); // 2026-11-30 12:00 in Dhaka
const fresh = () => eco.newProfile("ABC123", T0);
const match = (placement: number, roundWins = 0, items = 0) => ({ placement, roundWins, itemsCollected: items, roundsPlayed: 3 });

test("config matches the prototype numbers", () => {
  assert.equal(eco.config.startCoins, 300);
  assert.deepEqual(eco.config.matchPlacementCoins, [160, 110, 80, 60, 45, 30, 20, 10]);
  assert.deepEqual(eco.config.dailyRewards, [50, 60, 80, 100, 120, 150, 300]);
  assert.equal(eco.config.passTiers.length, 8);
  assert.equal(eco.config.premiumPassGems, 50);
});

test("match rewards follow the client formula", () => {
  assert.deepEqual(eco.matchReward(1, 0), { coins: 160, xp: 65, gems: 2 });
  assert.deepEqual(eco.matchReward(3, 1), { coins: 90, xp: 53, gems: 0 });
  assert.deepEqual(eco.matchReward(8, 2), { coins: 30, xp: 25, gems: 0 });
});

test("applyMatch pays, levels and counts quests", () => {
  const p = fresh();
  const r = eco.applyMatch(p, match(1, 2, 7), T0);
  assert.equal(r.coins, 180);
  assert.equal(p.coins, 480);
  assert.equal(p.gems, 62);
  assert.equal(p.xp, 105);
  assert.equal(r.levelAfter, 2);
  assert.equal(p.questMatches, 1);
  assert.equal(p.questItems, 7);
});

test("impossible results and spam are rejected", () => {
  const p = fresh();
  assert.throws(() => eco.applyMatch(p, match(9), T0), /Impossible/);
  assert.throws(() => eco.applyMatch(p, { ...match(1), roundWins: 4 }, T0), /Impossible/);
  assert.throws(() => eco.applyMatch(p, { ...match(1), itemsCollected: 999 }, T0), /Impossible/);
  eco.applyMatch(p, match(2), T0);
  assert.throws(() => eco.applyMatch(p, match(2), T0 + 5000), /Too many/);
  let t = T0;
  for (let i = 1; i < eco.limits.maxMatchesPerHour; i++) { t += 60_000; eco.applyMatch(p, match(5), t); }
  assert.throws(() => eco.applyMatch(p, match(5), t + 60_000), /Too many/);
  assert.doesNotThrow(() => eco.applyMatch(p, match(5), t + 3600_000));
});

test("daily reward once per Dhaka day and cycles", () => {
  const p = fresh();
  const got: number[] = [];
  for (let d = 0; d < 8; d++) {
    const now = T0 + d * 86400_000;
    got.push(eco.claimDaily(p, now));
    assert.throws(() => eco.claimDaily(p, now + 1000), /Already/);
  }
  assert.deepEqual(got, [50, 60, 80, 100, 120, 150, 300, 50]);
});

test("Dhaka day boundary: 23:30 UTC is already the next day", () => {
  assert.equal(eco.dayKey(Date.UTC(2026, 10, 30, 17, 59)), "2026-11-30");
  assert.equal(eco.dayKey(Date.UTC(2026, 10, 30, 18, 1)), "2026-12-01");
});

test("quests reset daily and claim once", () => {
  const p = fresh();
  assert.throws(() => eco.claimQuest(p, "play", T0), /not done/);
  eco.applyMatch(p, match(4), T0);
  assert.equal(eco.claimQuest(p, "play", T0), 60);
  assert.throws(() => eco.claimQuest(p, "play", T0), /Already/);
  const tomorrow = T0 + 86400_000;
  assert.throws(() => eco.claimQuest(p, "play", tomorrow), /not done/);
  eco.applyMatch(p, match(4), tomorrow);
  assert.equal(eco.claimQuest(p, "play", tomorrow), 60);
  assert.equal(p.matchesPlayed, 2);
});

test("ads capped at 5 per day", () => {
  const p = fresh();
  for (let i = 0; i < 5; i++) assert.equal(eco.grantAd(p, T0), 50);
  assert.throws(() => eco.grantAd(p, T0), /cap/);
  assert.equal(eco.grantAd(p, T0 + 86400_000), 50);
});

test("shop buy auto-equips, equip needs ownership", () => {
  const p = fresh();
  assert.throws(() => eco.buyItem(p, "skin", "shona"), /Not enough/);
  assert.equal(eco.buyItem(p, "skin", "lal"), 200);
  assert.equal(p.skin, "lal");
  assert.equal(p.coins, 100);
  assert.throws(() => eco.buyItem(p, "skin", "lal"), /Already owned/);
  assert.throws(() => eco.equipItem(p, "trail", "fire"), /Not owned/);
  eco.equipItem(p, "skin", "nila");
  assert.equal(p.skin, "nila");
});

test("season pass gating, premium and grants", () => {
  const p = fresh();
  assert.throws(() => eco.claimPassTier(p, 2, false), /Level too low/);
  assert.throws(() => eco.claimPassTier(p, 1, true), /Premium required/);
  eco.claimPassTier(p, 1, false);
  assert.equal(p.coins, 350);
  assert.throws(() => eco.claimPassTier(p, 1, false), /Already/);
  eco.unlockPremium(p);
  assert.equal(p.gems, 10);
  p.xp = 150;
  const r = eco.claimPassTier(p, 2, true);
  assert.equal(r.kind, 2);
  assert.ok(p.ownedSkins.includes("beguni"));
  assert.equal(p.skin, "nila");
});

test("week ids", () => {
  assert.equal(eco.weekId(Date.UTC(2026, 10, 30, 6)), "2026-W49");
  assert.equal(eco.weekId(Date.UTC(2027, 0, 1, 6)), "2026-W53");
});

test("friend codes", () => {
  assert.ok(eco.isFriendCode(eco.randomFriendCode()));
  assert.ok(!eco.isFriendCode("ab12cd"));
});

test("double match reward: once, uses an ad slot", () => {
  const p = fresh();
  assert.throws(() => eco.doubleMatchReward(p, T0), /Nothing/);
  eco.applyMatch(p, match(1, 1), T0);
  const coins = p.coins;
  assert.equal(eco.doubleMatchReward(p, T0), 170);
  assert.equal(p.coins, coins + 170);
  assert.equal(p.adsWatchedToday, 1);
  assert.throws(() => eco.doubleMatchReward(p, T0), /Nothing/);
});

test("ad slots are shared by ads, double reward and spin (cap 5)", () => {
  const p = fresh();
  for (let i = 0; i < 4; i++) eco.grantAd(p, T0);
  eco.spin(p, T0, 0.1);
  assert.throws(() => eco.spin(p, T0, 0.1), /cap/);
});

test("spin picks by weight; duplicates become coins", () => {
  assert.deepEqual({ k: eco.pickSpinPrize(0).kind, a: eco.pickSpinPrize(0).amount }, { k: 0, a: 50 });
  assert.equal(eco.pickSpinPrize(0.999).kind, 3, "last prize is the trail");
  const p = fresh();
  const r = eco.spin(p, T0, 0.93); // skin lal (weights 35,30,10,15,5,5 → 0.90-0.95)
  assert.equal(r.kind, 2);
  assert.ok(p.ownedSkins.includes("lal"));
  const again = eco.spin(p, T0, 0.93);
  assert.deepEqual([again.kind, again.amount], [0, eco.config.spinDuplicateCoins]);
});

test("bundle buy: price, both items, once, expiry", () => {
  const p = fresh();
  p.coins = 1000;
  assert.equal(eco.buyBundle(p, "starter", T0), 900);
  assert.equal(p.coins, 100);
  assert.ok(p.ownedSkins.includes("golap") && p.ownedTrails.includes("star"));
  assert.equal(p.skin, "golap");
  assert.throws(() => eco.buyBundle(p, "starter", T0), /Already/);
  const q = fresh();
  q.coins = 5000;
  assert.throws(() => eco.buyBundle(q, "starter", Date.UTC(2027, 1, 10)), /expired/);
  assert.throws(() => eco.buyBundle(q, "nope", T0), /Unknown/);
});

test("purchases grant gems or premium", () => {
  const p = fresh();
  assert.deepEqual(eco.grantPurchase(p, "gems_60"), { gems: 60, premium: false });
  assert.equal(p.gems, 120);
  eco.grantPurchase(p, "premium_pass_s1");
  assert.ok(p.premiumPass);
  assert.throws(() => eco.grantPurchase(p, "gems_9999"), /Unknown/);
});
