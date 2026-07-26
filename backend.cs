using System;
using System.Collections.Generic;
using System.Threading;
public class Backend
{
  public Uri Url {get;}
  private bool _alive=true;

  //Package Context
  private readonly ReaderWriterLockSlim _rwLock = new();


 //Defines the vairable Url 
  public Backend(Uri url)
  {
    Url = url;
  }

  public bool IsAlive
  {
    get
    {
      _rwLock.EnterReadLock();
      try{return _alive;}
      finally{ _rwLock.ExitReadLock();}

    }
    set
    {
      _rwLock.EnterReadLock();
      try{ _alive =value;}
      
      finally{ _rwLock.ExitReadLock();}
    }
  }
}
