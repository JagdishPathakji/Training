# WHAT THIS FILE CONTAINS:
	Why Singleton cannot depend on Scoped
	Can it depend on Transient ?

### 1. Why a Singleton CANNOT depend on Scoped ❌
- A Singleton is born when the app starts and lives forever.
- A Scoped service is supposed to live for 1 HTTP request, then die.

- If a Singleton grabs a Scoped service in its constructor, that Scoped service gets trapped inside the Singleton and can never die!
- ASP.NET Core detects this ("Captive Dependency") and refuses to run.

### 2. What about a Singleton depending on Transient? ⚠️
- ASP.NET Core doesn't crash on this, but because the Singleton's constructor runs only once at startup, the Transient object gets created once and held forever — secretly turning that Transient into a Singleton too!


In short: Scoped promises "one per HTTP request, disposed at request end" (which breaks inside a Singleton), while Transient only promises "a fresh instance for this caller" (so inside a Singleton, it safely lives with that Singleton).