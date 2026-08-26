namespace CheatMenu.BuildTest
{
    public interface IModModule
    {
        string TabName { get; }
        int TabPriority { get; }
        void EnsureData();
        void OnSelected();
        void OnDeselected();
        void Draw();
    }
}
