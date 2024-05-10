using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayModeDemo
{
    [UnityTest]
    public IEnumerator PlayModeDemoWithEnumeratorPasses()
    {
        yield return null;
        Assert.AreEqual(42, 42);
    }
    
    [UnityTest]
    public IEnumerator PlayModeDemoWithEnumeratorFail()
    {
        yield return null;
        Assert.AreEqual(42, 23);
    }
}
