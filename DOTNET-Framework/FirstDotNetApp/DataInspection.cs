using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataInspectionDemo
{

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
    }

    internal class DataInspection
    {
        public static void Run()
        {
            Product product = new Product
            {
                Id = 1,
                Name = "Sample Product",
                Price = 50000m
            };

            int[] discounts = { 1000, 2000, 3000, 4000, 5000 };
            decimal discountedPrice = product.Price - discounts[1];

            Console.WriteLine(product.Name);
            Console.WriteLine($"Original Price: {product.Price}");
            Console.WriteLine($"Discounted Price: {discountedPrice}");
        }

    }
}