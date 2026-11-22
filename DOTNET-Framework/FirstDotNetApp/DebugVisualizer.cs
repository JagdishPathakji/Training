using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DebugVisualizerDemo
{
    public static class DebugVisualizer
    {
        public static void Run()
        {
            // Standard string with standard newline (\n) characters
            string message = "Product: Laptop\nPrice: 50000\nStock: 25\nCategory: Electronics";

            // Standard string with escaped internal quotes (\") and newlines
            string json = "{\n  \"name\": \"Laptop\",\n  \"price\": 50000,\n  \"stock\": 25\n}";

            Console.WriteLine(message);
            Console.WriteLine(); // Blank line for spacing
            Console.WriteLine(json);
        }
    }
}
