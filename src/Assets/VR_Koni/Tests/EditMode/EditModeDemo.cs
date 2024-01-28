using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class EditModeDemo
{
    [Test]
    public void EditModeDemoSimplePasses()
    {
        Assert.AreEqual(42, 42);
    }
    
    [Test]
    public void EditModeDemoSimpleFail()
    {
        Assert.AreEqual(42, 23);
    }
}
