using FrameworkDemo.DbCalls;

namespace FrameworkDemo.BusinessLogic
{
    public static class BLDatabaseTest
    {
        public static string GetDatabaseName()
        {
            return DbConnectionTest.Run();
        }
    }
}
