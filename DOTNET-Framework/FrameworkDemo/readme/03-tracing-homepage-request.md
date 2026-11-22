# Trace a Home Page request
Say browser asks for:
```plaintext
/Home/Index
```
The MVC route registered by `RouteConfig.RegisterRoutes(...)` is the rule that tells the application how to interpret that path. In this project, it reads the parts as:
```plaintext
/Home/Index
  │    │
  │    └── action name: Index
  └─────── controller name: Home
```
The application then looks for HomeController and runs its Index action. That action returns the Home page.

This is one request path from URL to page.


# HOW MVC MAPS ABOVE REQUEST
In RouteConfig.cs the route rule is:
```csharp
routes.MapRoute(
    name: "Default",
    url: "{controller}/{action}/{id}",
    defaults: new
    {
        controller = "Home",
        action = "Index",
        id = UrlParameter.Optional
    }
);
```
Here,
MapRoute adds a URL-matching rule to MVC’s route list.
The url pattern has three named slots:
```
{controller}/{action}/{id}
```
So MVC reads `Home/Index` as:
```
controller - Home
action - Index
```
The id slot is optional, so this URL does not need a third part.


# HOW HOME PAGE MVC REQUEST RETURNS THE RESPONSE
The route sends the request to `Index` in `HomeController.cs`:
```csharp
public ActionResult Index() {

    ViewBag.Title = "Home Page";
    return View();
}
```
ViewBag.Title gives the page a title value. ViewBag is a place for the controller to pass small pieces of data to the page.

return View() tells MVC to create a web page using a view. Because this action is named Index and belongs to HomeController, MVC looks for:
```
Views/Home/Index.cshtml
```
The .cshtml file contains the page’s HTML, with optional C# code mixed in. 

For this request, MVC uses Views/Home/Index.cshtml as the page content and returns the finishes HTML to the browser.