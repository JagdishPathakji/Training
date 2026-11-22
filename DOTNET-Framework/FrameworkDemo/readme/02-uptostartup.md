# WHO RECEIVES A WEB REQUEST ?

A web application needs a program to receive requests from a browser and pass them to the application or application code. In this project, that program is IIS, which stands for Internet Information Services.

IIS is Microsoft's web server. A web server is software that receives web requests and helps send back the right response.

For example, when a browser asks for the Home page, `IIS receives that request` and `hands it to the ASP.NET application` running your project:
```plaintext
1. Browser asks for a page
2. IIS receives the request
3. Your ASP.NET application handles it
4. A response goes back to the browser
```
IIS is not a folder or a source file in your project. It is software on the computer that runs the application. 


# WHAT IS ASP.NET ?
ASP.NET is Microsoft's web framework for building web application. A framework is a set of ready-made code and rules that helps an application do common work.

In this project, ASP.NET helps receive a request from IIS and direct to the right part of your code. For example, it helps the application decide whether a request is for the Home page or for article data.

```plaintext
Browser -> IIS -> ASP.NET -> The matching part of your project
```

# Global.asax AND ITS C# FILE
Global.asax is a small file that tells ASP.NET which C# class handles important events in the application's lifetime. An event is something that happens, such as the application starting.

In our project, `Global.asax` points to a class named `WebApiApplication` in `Global.asax.cs`.

The class has method called `Application_Start`. ASP.NET calls this method when the application starts.

This file does not run every time a user clicks a link. It runs when the application starts - for example, when the web server first loads it. 


# WHAT Application_Start SETS UP ?
In `Global.asax.cs`, ASP.NET calls `Application_Start` when the application starts. Inside it, the project runs several setup method:
```csharp
/*
An area is a way to group a section of an MVC website. It gives that section its own controllers, pages, and URL rules, while keeping them organized separately from the main site.

Your project has an area called HelpPage in the Areas/HelpPage folder. It contains pages that document the API. Its registration code tells MVC which URLs should open those pages.

This line asks MVC to find and register the application’s areas, including HelpPage. Without it, MVC might not recognize the Help Page section’s URL rules, so its pages could be unavailable.
*/
AreaRegistration.RegisterAllAreas();
/*
Our project handles API requests such as `GET /api/articles`. This line tells Web API to run the setup method named `Register` in `WebApiConfig.cs`.

That setup prepares Web API to handle those requests - for example, it registers URL rules so Web API can find the controller and action that should be respond.

Without this line, Web API's setup method would not run when the application starts. The API could then lack the URL rules and other settings it needs.
*/
GlobalConfiguration.Configure(WebApiConfig.Register);
/*
A filter is a rule that MVC can apply around page requests. "Global" means the rule is registered for MVC pages across the application, rather than being attached to just one page action.

This line passes MVC’s shared list of filters to your project’s FilterConfig.RegisterGlobalFilters method. That method adds an error-handling filter to the list currently.

Without this setup call, that filter would not be added to MVC’s global list. The line applies to MVC page requests; it does not set up Web API’s error handling.
*/
FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
/*
A route is a rule that connects a URL to the code that handles it. This lines gives MVC its shared list of routes, then asks your project's RouteConfig method to add the page URL rules to that list.

For example, your project’s default MVC route lets a URL such as /Home/Index select the HomeController and its Index action, which displays the Home page.

Without this line, MVC would not register those page routes during startup, so URLs like /Home/Index might not reach their intended page code.

This is for MVC pages. Web API has its own setup and routes.
*/
RouteConfig.RegisterRoutes(RouteTable.Routes);
/*
A bundle is a group of browser files—such as JavaScript or CSS—that the application can include in a page together.

This line gives your project’s BundleConfig method MVC’s shared list of bundles. The method adds groups for files used by the website’s pages, such as jQuery, Bootstrap, and CSS.

Without this setup call, those bundles would not be registered, so pages that refer to them could fail to load those grouped files. This line prepares page assets; it does not handle API requests.
*/
BundleConfig.RegisterBundles(BundleTable.Bundles);
```


# WHAT HAPPENS AFTER STARTUP ?
Once `Application_Start` has finished, the application is ready to handle requests. it does not keep running those 5 setup files for every request. They have already prepared the application.

When a request arrives, the application looks at its URL and decides which part of the project should handle it. For example:

```plaintext
/Home/Index       → Home page code
/api/articles     → Article API code
```

The component that matches a URL to the right code is called routing.