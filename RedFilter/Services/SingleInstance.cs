namespace RedFilter.Services;
public sealed class SingleInstance : IDisposable { readonly Mutex mutex; public bool IsOwner{get;} public SingleInstance(){mutex=new(true,@"Local\Lumos.Singleton",out var owner);IsOwner=owner;} public void Dispose(){if(IsOwner)mutex.ReleaseMutex();mutex.Dispose();} }
