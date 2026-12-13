using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Diagnostics;
using System.Web.Http.ExceptionHandling;

namespace FrameworkDemo.Exceptions
{
    public class GlobalExceptionLogger : ExceptionLogger
    {
    
        public override void Log(ExceptionLoggerContext context)
        {
            // Log the exception details to the debug output window.
            Debug.WriteLine("GLOBAL EXCEPTION LOGGER CALLED");
            Debug.WriteLine("Exception Type: " + context.Exception.GetType().FullName);
            Debug.WriteLine("Exception occurred: " + context.Exception.Message);
            Debug.WriteLine("Stack Trace: " + context.Exception.StackTrace);
        }
    }
}
