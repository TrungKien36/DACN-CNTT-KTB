import test from "node:test";
import assert from "node:assert/strict";

// Import mock API service to test state machine transitions and canonical shapes
import { MockApiService } from "./src/services/mock-api.ts";
import { checkAnswer, nextLevel, placementResult, replenish } from "../backend-core/src/domain.js";

test("1. Canonical CAT Algorithm & 12-question Placement Flow", async () => {
  const api = new MockApiService();
  const session = await api.startPlacement();

  assert.equal(session.total, 12, "CAT test must have 12 questions");
  assert.equal(session.index, 1, "Initial question index must be 1");
  assert.equal(session.level, 3, "Initial placement level must be Level 3 (B1)");
  assert.ok(session.question?.id, "Question must have an ID");
  assert.ok(Array.isArray(session.question?.options), "Question must have options");

  let currentSessionId = session.sessionId;
  let currentQ = session.question;
  let currentLevel = session.level;
  let finalResult = null;

  // Answer 12 questions alternating correct and incorrect
  for (let i = 1; i <= 12; i++) {
    // Select an option (alternate correct and incorrect)
    const isAnswerCorrect = i % 2 !== 0;
    // For level 1..6 question bank, options are available
    const answerToSubmit = isAnswerCorrect ? currentQ.options[0] : "wrong_answer_choice";

    const res = await api.submitPlacementAnswer(currentSessionId, currentQ.id, answerToSubmit);
    assert.equal(res.total, 12);

    if (i < 12) {
      assert.ok(res.nextQuestion, `Question ${i} must return nextQuestion`);
      assert.equal(res.index, i + 1);
      currentQ = res.nextQuestion;
      currentLevel = res.level;
    } else {
      // 12th answer must produce the final placement result!
      assert.ok(res.result, "Question 12 must return result");
      finalResult = res.result;
    }
  }

  assert.ok(finalResult, "Final placement result must be generated");
  assert.equal(finalResult.history.length, 12, "History must contain exactly 12 answers");
  assert.ok(["A1", "A2", "B1", "B2", "C1", "C2"].includes(finalResult.cefr), "CEFR must be valid");
  assert.ok(finalResult.toeicEstimate?.min >= 10 && finalResult.toeicEstimate?.max <= 990, "TOEIC range valid");
  assert.ok(finalResult.ieltsEstimate?.min >= 1.0 && finalResult.ieltsEstimate?.max <= 9.0, "IELTS range valid");
  assert.ok(["general", "ielts", "toeic"].includes(finalResult.recommendedTrack), "Track must be valid");
});

test("2. Lesson Flow: Wrong Answer -> Heart Decrement -> Retry -> Complete (+30 XP)", async () => {
  const api = new MockApiService();
  const meBefore = await api.getMe();
  const initialHearts = meBefore.stats.hearts;
  const initialXp = meBefore.stats.xp;

  // Submit wrong answer
  const wrongRes = await api.submitAnswer("lesson_gen_3", {
    questionId: "q_match_2",
    answer: "wrong_choice",
    attemptId: "11111111-2222-4333-8444-555555555555",
  });
  assert.equal(wrongRes.correct, false, "Answer must be marked incorrect");
  const meAfterWrong = await api.getMe();
  assert.equal(meAfterWrong.stats.hearts, initialHearts - 1, "Wrong answer must decrement heart by 1");
  const replay = await api.submitAnswer("lesson_gen_3", {
    questionId: "q_match_2", answer: "wrong_choice", attemptId: "11111111-2222-4333-8444-555555555555"
  });
  assert.equal(replay.stats.hearts, meAfterWrong.stats.hearts, "Retrying the same request cannot consume another heart");
  await assert.rejects(api.submitAnswer("lesson_gen_3", {
    questionId: "q_mcq_1", answer: "wrong_choice", attemptId: crypto.randomUUID()
  }), e => e.error?.code === "INVALID_QUESTION");

  await assert.rejects(api.completeLesson("lesson_gen_3"), e => e.error?.code === "INCOMPLETE");
  await api.submitAnswer("lesson_gen_3", {
    questionId: "q_match_2", attemptId: crypto.randomUUID(),
    answer: { Inconvenience: "Sự bất tiện", Apologize: "Xin lỗi chân thành", Resolve: "Giải quyết sự cố", Compensation: "Khoản đền bù" }
  });
  // Complete a new lesson only after its actual questions are correct.
  const completeRes = await api.completeLesson("lesson_gen_3");
  assert.equal(completeRes.completed, true);
  assert.equal(completeRes.xpAwarded, 30, "First-time completion must award 30 XP");
  assert.equal(completeRes.stats.xp, initialXp + 30, "XP must increase by 30");
});

test("3. Idempotent Lesson Completion: Repeated Complete Awards 0 XP", async () => {
  const api = new MockApiService();
  const meBefore = await api.getMe();

  // Complete lesson_gen_3 again (already completed in test 2)
  const repeatCompleteRes = await api.completeLesson("lesson_gen_3");
  assert.equal(repeatCompleteRes.completed, true);
  assert.equal(repeatCompleteRes.xpAwarded, 0, "Repeated completion must award 0 XP (idempotence)");

  const meAfter = await api.getMe();
  assert.equal(meAfter.stats.xp, meBefore.stats.xp, "XP must not increase on repeated completion");
});

test("4. Review Flow on Completed Lesson: +1 Heart, 0 XP, 30-min Cooldown", async () => {
  const api = new MockApiService();
  // Ensure hearts < 5 to allow replenishment
  const meBefore = await api.getMe();
  assert.ok(meBefore.stats.hearts < 5, "Hearts must be below max to review for hearts");
  const expectedHearts = meBefore.stats.hearts + 1;

  await assert.rejects(api.completeReview("lesson_gen_1"), e => e.error?.code === "INCOMPLETE");
  for (const [questionId, answer] of [
    ["q_mcq_1", "It is a pleasure to make your acquaintance."],
    ["q_match_1", { Colleague: "Đồng nghiệp", Deadline: "Hạn chót", Negotiate: "Đàm phán", Promote: "Thăng chức" }],
    ["q_order_1", "Would you be available for a brief call?"],
    ["q_fill_1", "finalize"], ["q_listen_1", "finalize"]
  ]) await api.submitAnswer("lesson_gen_1", {questionId,answer,attemptId:crypto.randomUUID()});
  const xpBeforeReview = (await api.getMe()).stats.xp;
  // Complete review on completed lesson 'lesson_gen_1'
  const reviewRes = await api.completeReview("lesson_gen_1");
  assert.equal(reviewRes.stats.xp, xpBeforeReview, "Review must not award XP");
  assert.equal(reviewRes.heartsRestored, 1, "Review must restore exactly 1 heart");
  assert.equal(reviewRes.stats.hearts, expectedHearts, "Hearts must increment by 1");

  // Immediate second review should trigger 429 REVIEW_COOLDOWN
  let cooldownError = null;
  try {
    await api.completeReview("lesson_gen_1");
  } catch (err) {
    cooldownError = err;
  }
  assert.ok(cooldownError, "Second review within 30 min must be rejected with cooldown");
  assert.equal(cooldownError.response?.status, 429, "Status must be 429 REVIEW_COOLDOWN");

  // Review on uncompleted lesson must trigger 403 REVIEW_LOCKED
  let lockedError = null;
  try {
    await api.completeReview("lesson_uncompleted_99");
  } catch (err) {
    lockedError = err;
  }
  assert.ok(lockedError, "Review on uncompleted lesson must be rejected");
  assert.equal(lockedError.response?.status, 403, "Status must be 403 REVIEW_LOCKED");
});

test("5. Matching Answer Validation in Domain: Object Map vs String", () => {
  const matchingQuestion = {
    type: "matching",
    answer: { Colleague: "Đồng nghiệp", Deadline: "Hạn chót" },
  };

  // Correct object map
  const correctObj = { Colleague: "Đồng nghiệp", Deadline: "Hạn chót" };
  assert.equal(checkAnswer(matchingQuestion, correctObj), true, "Matching with identical object map must pass");

  // Inverted pairs
  const wrongObj = { Colleague: "Hạn chót", Deadline: "Đồng nghiệp" };
  assert.equal(checkAnswer(matchingQuestion, wrongObj), false, "Matching with mismatched pairs must fail");

  // String answer (the bug Codex caught)
  const stringAnswer = "Colleague: Đồng nghiệp";
  assert.equal(checkAnswer(matchingQuestion, stringAnswer), false, "String answer must fail matching check");
});
