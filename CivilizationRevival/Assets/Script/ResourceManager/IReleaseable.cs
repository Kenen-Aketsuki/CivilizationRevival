using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


internal interface IReleaseable
{
    public abstract void Release();

    public abstract void ReduceRefCount();

    public abstract void AddRefCount();

    public abstract bool isRefCountZero { get; }
}

