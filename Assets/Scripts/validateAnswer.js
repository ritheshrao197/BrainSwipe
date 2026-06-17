const { onCall, HttpsError } = require("firebase-functions/v2/https");
const { initializeApp } = require("firebase-admin/app");
const { getFirestore, FieldValue } = require("firebase-admin/firestore");

initializeApp();
const db = getFirestore();

const RATE_LIMIT_WINDOW_MS = 60_000;
const RATE_LIMIT_MAX_SUBMISSIONS = 30;
const MIN_PLAUSIBLE_RESPONSE_MS = 200;

/**
 * Server-side answer validation for any score touching a leaderboard or ranked mode.
 * The correct answer is never shipped to the client in plaintext for these modes -
 * this function is the only place correctness is decided, and currency is only ever
 * written here (Admin SDK), never directly by the client - see firestore.rules.
 */
exports.validateAnswer = onCall(async (request) => {
  const uid = request.auth?.uid;
  if (!uid) {
    throw new HttpsError("unauthenticated", "Must be signed in.");
  }

  const { questionId, submittedAnswer, clientTimeMs } = request.data;
  if (!questionId || submittedAnswer === undefined || !clientTimeMs) {
    throw new HttpsError("invalid-argument", "Missing required fields.");
  }

  await checkRateLimit(uid);

  const questionSnap = await db.collection("contentBank").doc(questionId).get();
  if (!questionSnap.exists) {
    throw new HttpsError("not-found", "Question not found.");
  }

  const question = questionSnap.data();
  const isCorrect = String(submittedAnswer) === String(question.correctAnswer);

  // Plausibility check blunts scripted/bot submissions: reject times faster than a
  // human could plausibly answer, or slower than the question's own time limit.
  const isTimePlausible =
    clientTimeMs >= MIN_PLAUSIBLE_RESPONSE_MS && clientTimeMs <= question.timeLimitMs;

  const awarded = isCorrect && isTimePlausible
    ? { xp: question.rewardXP, coins: question.rewardCoins }
    : { xp: 0, coins: 0 };

  if (awarded.xp > 0 || awarded.coins > 0) {
    await db.collection("profiles").doc(uid).update({
      xp: FieldValue.increment(awarded.xp),
      coins: FieldValue.increment(awarded.coins),
    });
  }

  return { isCorrect, isTimePlausible, awarded };
});

async function checkRateLimit(uid) {
  const rateLimitRef = db.collection("rateLimits").doc(uid);
  const now = Date.now();
  const snap = await rateLimitRef.get();
  const data = snap.exists ? snap.data() : { windowStart: now, count: 0 };

  if (now - data.windowStart > RATE_LIMIT_WINDOW_MS) {
    data.windowStart = now;
    data.count = 0;
  }

  data.count += 1;
  if (data.count > RATE_LIMIT_MAX_SUBMISSIONS) {
    throw new HttpsError("resource-exhausted", "Too many submissions, slow down.");
  }

  await rateLimitRef.set(data);
}
