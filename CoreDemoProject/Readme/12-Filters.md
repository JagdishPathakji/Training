# WHAT THIS FILE CONTAINS:
    Types of Filter and Flow
    
1. Authorization Filters `(IAuthorizationFilter)` → Run first; decide if the user is allowed ([Authorize]).

2. Action Filters (IActionFilter / IAsyncActionFilter) → Run after Model Binding, right before & after your Controller method (like your `ValidationActionFilter`).

3. Exception Filters (`IExceptionFilter`) → Catch unhandled exceptions inside MVC actions

4. Result Filters (`IResultFilter`) → Run right before & after IActionResult (Ok(...)) writes the response.

Incoming Request (after Middlewares & Routing)
  │
  ▼  1. Authorization Filter  (IAuthorizationFilter)
  │     └── Unauthorized? -> Short-circuits (401/403) & EXITS immediately!
  │
  ▼  Model Binding & Validation  (populates DTOs + ModelState)
  │
  ▼  3. Action Filter — BEFORE  (OnActionExecuting)
  │     └── e.g. ValidationActionFilter: invalid ModelState? -> sets Result (400) & SKIPS Controller!
  │
  ▼  Controller Action Runs  (e.g. CreateArticle -> returns Ok(result))
  │
  ▼  3. Action Filter — AFTER   (OnActionExecuted)
  │
  │     ┌── (If Action Filter or Controller threw an exception) ──▶ 4. Exception Filter (IExceptionFilter)
  │     │                                                             └── Sets Result & ExceptionHandled = true
  ▼     ▼
  5. Result Filter — BEFORE  (OnResultExecuting)
  │
  ▼  IActionResult Executes  (serializes Response<T> to JSON & writes to Response)
  │
  ▼  5. Result Filter — AFTER   (OnResultExecuted)