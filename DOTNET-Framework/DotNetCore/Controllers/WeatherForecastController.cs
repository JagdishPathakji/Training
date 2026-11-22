/*
This line makes names from the `Microsoft.AspNetCore.Mvc` namespace available in this file. The controller uses several names from that namespace:
- [ApiController]
- [Route]
- [HttpGet]
- ControllerBase

Without the `using` line, you'd need to write each name with its full namespace. Microsoft.AspNetCore.Mvc is a namespace provided by ASP.NET Core. It contains the controller and API types used in this file.
*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
/*
Using a namespace to group the controllers
*/
namespace DotNetCore.Controllers
{
    [Authorize]
    /*
    This attribute marks the class that follows it as a `web API controller`. ASP.NET Core reads that metadata when it discovers controllers and applies API-specific behavior to the controller's actions.

    So the role of this line is: mark this class as an API controller and enable API-specific framework behavior

    What behavior does it enables?
    - Attribute routing is required. The controller or its actions must declare routes using attributes such as [Route] and [HttpGet]
    - Invalid requests data can produce automatic HTTP 400 response.
    - Some parameter sources can be inferred. For example, ASP.NET Core can infer whether a parameter should come from the route, query string, or request body based on the action’s parameters and types.
    */
    [ApiController]
    /*
    This attribute gives the controller a route pattern. ASP.NET Core uses route patterns to match incoming URL paths to controller actions.

    For this controller:
        public class WeatherForecastController : ControllerBase
    the special token [controller] is replaced with the controller's name after removing the ending `Controller`.
    WeatherForecaseController -> WeatherForecast

    So, this controller's route prefix is:
        WeatherForecast
    */
    [Route("[controller]")]
    /*
    `public class WeatherForecastController : ControllerBase`
    This line declares the controller class and says it inherits from ASP.NET Core's `ControllerBase`.

    Why inherit from `ControllerBase`?
    A regular C# class can contain methods, but it doesn't automatically have the API controller helpers. Inheriting from it gives this class the standard base for handling API requests.
    The ControllerBase class provides many properties and methods that are useful for handling HTTP requests. 
    */
    public class WeatherForecastController : ControllerBase
    {
        /*
        private variable declared used by the actions inside this controller.
        */
        private static readonly string[] Summaries =
        [
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        ];

        /*
        This attribute applies to the action method immediately below it. It tells ASP.NET Core that the action handles HTTP GET requests, and assigns a name to its route.

        What is `Name="GetWeatherForecast"` for ?
        This is the route's name. Other code can use a route name when it needs to generate a URL to this endpoint. It can also be used as metdata by API tooling.

        It is not:
            - part of the URL path,
            - the HTTP method,
            - or the C# method name.
        */
        [HttpGet(Name = "GetWeatherForecast")]
        /*
        This line declares the action method that will produce the forecast data when a matching request arrives. 

        `public` makes the method accessible to ASP.NET Core's controller system. The framework needs to find and invoke it when a request matches its route and HTTP method.
        
        IEnumerable<WeatherForecast>
        This is the method’s return type: it promises to return a sequence of values, where each value is a WeatherForecast.

        Get is the C# method name. Naming the method Get is conventional and readable, but the name itself does not decide which HTTP method invokes it. The [HttpGet] attribute above it does that.

        How does it become an action?
        It is a public method on a controller, and it has the [HttpGet] attribute. ASP.NET Core treats it as an action associated with that HTTP method and the controller’s route.

        So the signature tells us: this action can be called for its mapped GET route, takes no input, and returns a sequence of forecasts.
        */
        public IEnumerable<WeatherForecast> Get()
        {
            /*
            Its job is to create five forecast objects and return them from Get().

            The method returns that array. ASP.NET Core receives the objects, serializes them into JSON, and sends them in the HTTP response. Each request runs this code again, so the temperatures and summaries can change.
            */
            return Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                /*
                Random is a .NET class for generating pseudo-random numbers.
                Shared is a built-in, shared Random instance. The code can reuse it instead of creating a new generator every time it needs a number. It’s safe to use from multiple threads.
                Next(...) asks that generator for an integer. 
                */
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();
        }
    }
}