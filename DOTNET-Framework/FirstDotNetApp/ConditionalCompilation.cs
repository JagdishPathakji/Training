using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ConditionalCompilationDemo
{
    internal class ConditionalCompilation
    {
        public static void Run()
        {
            Console.WriteLine("Program started.");

            #if DEBUG
                Console.WriteLine("Debug-specific code is included."); 
                Debug.WriteLine("Debugging information: Program is running in DEBUG mode.");
            #endif

            #if RELEASE
                Console.WriteLine("Release symbol is defined.");
            #endif

            Console.WriteLine("Program finished.");
            Console.ReadLine();
        }
    }
}
