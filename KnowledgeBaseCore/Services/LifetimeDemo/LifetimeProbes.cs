using System;

/*
Each constructor prints when DI creates an instance. Each instance gets a Guid so the endpoint can show whether two resolutions returned the same object. 
*/
namespace KnowledgeBaseCore.Services.LifetimeDemo
{
    public sealed class SingletonProbe
    {
        public Guid InstanceId { get; } = Guid.NewGuid();

        public SingletonProbe()
        {
            Console.WriteLine($"Singleton created: {InstanceId}");
        }
    }

    public sealed class ScopedProbe
    {
        public Guid InstanceId { get; } = Guid.NewGuid();

        public ScopedProbe()
        {
            Console.WriteLine($"Scoped created: {InstanceId}");
        }
    }

    public sealed class TransientProbe
    {
        public Guid InstanceId { get; } = Guid.NewGuid();

        public TransientProbe()
        {
            Console.WriteLine($"Transient created: {InstanceId}");
        }
    }
}