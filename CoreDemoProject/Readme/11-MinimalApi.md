# WHAT THIS FILE CONTAINS:
    Minimal APIs in short

Controllers (CLArticleController) carry full MVC machinery (controller activation, ModelState, MVC filter pipeline, action descriptors) — great for large structured APIs, but overkill for tiny endpoints (microservices, quick status/health endpoints, lightweight reads, webhooks).

Minimal APIs let you map an HTTP route directly to a lambda/method in a few lines with less boilerplate, lower memory overhead, and direct DI parameter injection — while still sharing the same CorrelationIdMiddleware, GlobalExceptionMiddleware, CORS, Rate Limiting, and JWT Auth!