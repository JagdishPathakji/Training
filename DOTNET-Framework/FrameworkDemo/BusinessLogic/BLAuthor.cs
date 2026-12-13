using FrameworkDemo.DbCalls;
using FrameworkDemo.Models.DTO;
using System.Collections.Generic;

namespace FrameworkDemo.BusinessLogic
{
    public static class BLAuthor
    {
        public static List<dtoAuthor> GetAll()
        {
            return DbAuthor.GetAll();
        }
    }
}
