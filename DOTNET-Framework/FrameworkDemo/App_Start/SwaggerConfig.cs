using Swashbuckle.Application;
using System;
using System.IO;
using System.Web;
using System.Web.Http;
using WebActivatorEx;

[assembly: WebActivatorEx.PreApplicationStartMethod(
    typeof(FrameworkDemo.App_Start.SwaggerConfig),
    "Register"
)]

namespace FrameworkDemo.App_Start
{
    public class SwaggerConfig
    {
        public static void Register()
        {
            GlobalConfiguration.Configuration
                .EnableSwagger(c =>
                {
                    c.SingleApiVersion("v1", "FrameworkDemo API");

                    c.ApiKey("api_key")
                    .Description("JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"")
                    .Name("Authorization")
                    .In("header");

                    c.OperationFilter<AssignOAuth2SecurityRequirements>();

                    c.IncludeXmlComments(
                        Path.Combine(
                            AppDomain.CurrentDomain.BaseDirectory,
                            "bin",
                            "FrameworkDemo.XML"
                        )
                    );
                })
                .EnableSwaggerUi(c =>
                {
                    c.EnableApiKeySupport("Authorization", "header");
                });
        }
    }
}
