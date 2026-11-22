using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace FrameworkDemo
{
    internal class Program
    {
        static void Main(string[] args)
        {

            // immediate window
            // 7 types of filters (action, etc)
            // attributes
            // exceptions in detail and its types

            //CallStackDemo.CallStack.Run();
            //ConditionalBreakpointDemo.ConditionalBreakpoint.Run();
            //EditAndContinueDemo.EditAndContinue.Run();
            //DataInspectionDemo.DataInspection.Run();
            //DebugVisualizerDemo.DebugVisualizer.Run();
            //ConditionalCompilationDemo.ConditionalCompilation.Run();

            int price = 1000;
            int discount = 20;
            int tax = 100;

            int discountAmount = CalculateDiscount(price, discount);

            int finalPrice = price - discountAmount + tax;

            Console.WriteLine("Discount amount: " + discountAmount);
            Console.WriteLine("Final price: " + finalPrice);
        }

        static int CalculateDiscount(int price, int discount)
        {
            int amount = price * discount / 100;

            return amount;
        }
    }
}


/*
ctrl + F5 to run the program without debugging
F5 to run the program with debugging
F5 to continue the execution after a breakpoint
Shift + F5 to stop the debugging
Ctrl + Shift + F5 to restart the debugging
*/