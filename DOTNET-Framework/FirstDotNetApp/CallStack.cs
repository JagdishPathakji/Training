using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallStackDemo
{
    public static class CallStack
    {
        public static void Run()
        {

            int price = 2000;
            int discountPercentage = 10;

            int finalPrice = CalculateTotal(price, discountPercentage);

            Console.WriteLine("Final price: ", finalPrice);
        }

        private static int CalculateTotal(int price, int discountPercentage)
        {
            int discount = CalculateDiscount(price, discountPercentage);
            return price - discount;
        }

        private static int CalculateDiscount(int price, int discountPercentage)
        {
            int discount = price * discountPercentage / 100;
            Console.WriteLine("Discount Calculated" + discount);

            return discount;
        }
    }
}
