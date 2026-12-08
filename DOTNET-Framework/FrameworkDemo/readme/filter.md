# Step 1: What a filter is, and how it differs from middleware
A filter is a piece of code that ASP.NET Web API runs at a known point while it is processing a request for a controller action.

For example, an authorization filter can check the request before the action runs:
1. request arrives
2. web api finds the controller and action
3. authorization filter runs
4. if allowed: the action runs, otherwise a error response is returned without running the action

A filter is like a checkpoint placed around an action. It lets you run shared code without repeating in every action.

A simple example:
Imagine three actions that all require an authenticated user. Instead of checking for authentication in each action, you can create an authorization filter that checks for authentication before the action runs. If the user is not authenticated, the filter can return an error response without executing the action.

Middleware:
  Wider reach; can run before and after Web API processes the request.
  Can authenticate a request, as your OWIN JWT middleware does.
  Does not depend on a particular controller action being selected.

Filter:
  Web API-specific; runs at a defined action-processing stage.
  Can authenticate, authorize, run around an action, or handle certain exceptions,
  depending on its filter type.
  Can be attached globally, to a controller, or to an action.  