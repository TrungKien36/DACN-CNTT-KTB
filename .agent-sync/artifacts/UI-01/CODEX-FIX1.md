# UI-01-FIX1 — session cancellation and validated review rewards

Owner: Codex, explicitly authorized by user after two Antigravity correction loops. Status: passed for the two reproduced defects. Original rejected handoff is preserved in CODEX-REVIEW.md; this follow-up does not retroactively change that review.

## Changes

- Introduced one shared authentication generation for HTTP responses, token storage and Zustand. Logout/demo/identity changes invalidate pending refreshes, clear user/cache immediately and stop automatic session restoration. Delayed success and failure responses cannot write tokens, retry protected requests or clear a newer login. Login/register API helpers no longer write tokens independently. Refresh is single-flight, bounded by timeout and one retry; rejected refreshed credentials clear the session.
- Demo answer receipts are validated against their actual lesson and are idempotent by request ID. Completion requires correct answers to all questions. Matching answers are checked as maps instead of automatically accepted.
- Review rewards require correct answers for every question after both the last reward and original lesson completion. Reward is +1 heart, no XP; completed-lesson eligibility and 30-minute cooldown remain enforced.
- Added reproducible `npm test` runner with the existing TypeScript dependency and Node's module hooks (Node 24+). Corrected previous positive tests that incorrectly completed a lesson without answering it and reviewed without doing a review.

## Verification

- `npm test` in client: **11/11 pass**, including late refresh/logout, old refresh failure/new login, concurrent refresh, late login response, stale HTTP user response, bounded unauthorized retry, incomplete review rejection, actual complete review, idempotent attempts and completion.
- TypeScript no-emit: pass.
- Full Next.js production build into isolated `.next-check`: pass, 12 pages generated. Existing preview on port 3000 was not overwritten. Smoke checks started a separate loopback server and client in the same verification process.
- HTTP smoke checks: landing, dashboard, login and review route return 200. This confirms page availability, not live database behavior.

## Boundaries

No backend/AI changes, no third Antigravity loop, no remote push or deployment. PostgreSQL/Redis integration, real OAuth cookie behavior in browser and live AI/audio still require project-wide QA. These unit tests use controlled delayed HTTP responses and actual client code; they do not certify production readiness.
