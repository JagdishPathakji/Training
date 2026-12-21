using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Web.Http;
using System.Web.Http.ExceptionHandling;
using FrameworkDemo.Exceptions;
using System.Web.Http.Cors;
using FrameworkDemo.Filters;

namespace FrameworkDemo
{
    public static class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            // CORS
            // origin, headers, methods
            EnableCorsAttribute cors = new EnableCorsAttribute(
                "http://localhost:3000", 
                "Content-Type,Authorization", 
                "GET,POST,PUT,DELETE,OPTIONS"
            );

            config.EnableCors(cors);


            // Return JSON instead of XML by default.
            config.Formatters.Remove(
                config.Formatters.XmlFormatter);

            config.Formatters.JsonFormatter
                .SupportedMediaTypes.Add(
                    new MediaTypeHeaderValue("application/json"));

            config.Services.Add(
                typeof(IExceptionLogger),
                new GlobalExceptionLogger()
            );

            config.Services.Replace(
                typeof(IExceptionHandler),
                new GlobalExceptionHandler()
            );

            // Register JWT authentication filter
            // When a request reaches Web API's authentication stage, Web API calls your filter's AuthenticateAsync() method.
            config.Filters.Add(new JwtAuthenticationAttribute());

            // Web API routes
            config.MapHttpAttributeRoutes();

            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );
        }
    }
}
