using System;
using UniRx;

namespace Utilities
{
    public abstract class Singleton<T> where T : new()
    {
        private static T _instance;
        private static readonly object syncObj = new object();
        public static bool Exist;

        public static T Instance
        {
            get
            {
                lock (syncObj)
                {
                    if (_instance == null)
                    {
                        Exist = true;
                        _instance = new T();
                    }

                    return _instance;
                }
            }
        }

        protected readonly CompositeDisposable Disposable = new();

        public virtual void Release()
        {
            lock (syncObj)
            {
                Disposable.Dispose();
                _instance = default;
                Exist = false;
            }
        }
    }
}
