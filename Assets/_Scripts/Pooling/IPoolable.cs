namespace Turtinia.Pooling
{
    // Implement on any component of a pooled prefab that has state to reset between uses.
    public interface IPoolable
    {
        // The object is about to be reused. Its position is already set and it is still inactive.
        void OnTakenFromPool();

        // The object is being put back, just before it is deactivated.
        void OnReturnedToPool();
    }
}
