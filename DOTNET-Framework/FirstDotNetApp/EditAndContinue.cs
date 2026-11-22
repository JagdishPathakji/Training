using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EditAndContinueDemo
{
    internal class EditAndContinue
    {
        public static void Run()
        {
            int price = 2000;
            int discountPercentage = 10;

            int discount = price * discountPercentage / 100;

            Console.WriteLine("Discount: " + discount);

            int finalPrice = price - discount;

            Console.WriteLine("Final price: " + finalPrice);
        }
    }
}
