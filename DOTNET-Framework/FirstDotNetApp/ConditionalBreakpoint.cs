using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ConditionalBreakpointDemo
{
    internal class ConditionalBreakpoint
    {
        public static void Run()
        {
            int[] prices = { 100, 250, 400, -50, 600, -20 };

            for (int i = 0; i < prices.Length; i++)
            {
                int price = prices[i];

                int finalPrice = CalculateFinalPrice(price);

                Console.WriteLine(
                    "Price: " + price +
                    ", Final price: " + finalPrice
                );
            }
        }
        private static int CalculateFinalPrice(int price)
        {
            return price - 10;
        }
    }
}


// Hit Count in a breakpoint lets you control how many times a line must execute before the debugger stops there.
// A temporary breakpoint is a breakpoint that automatically removes itself after it is hit once.
// A Tracepoint in Visual Studio is a breakpoint that lets you print diagnostic information to the Output window without pausing program execution.