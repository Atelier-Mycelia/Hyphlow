namespace AtMycelia.Hyphlow.EditorExt
{
    public interface IModuleDispatcher
    {
        void AddModule(object module);
        void RemoveModule(object module);
        void ClearModules();
        void SetSubs(bool on);
    }

    public interface IModuleDispatcher<T> : IModuleDispatcher
    {
        void AddModule(T module);
        void RemoveModule(T module);

    }
}