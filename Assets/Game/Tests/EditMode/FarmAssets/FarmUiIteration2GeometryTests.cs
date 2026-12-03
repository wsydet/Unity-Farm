using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
namespace Game.FarmWorkbench.Tests
{
    public class FarmUiIteration2GeometryTests
    {
        [TestCase(0,-500)] [TestCase(20,-250)] [TestCase(200,0)] [TestCase(380,250)] [TestCase(400,500)] [TestCase(-1,0)] [TestCase(401,0)]
        public void EdgeVelocityIsDirectionalAndStopsOutside(float y,float expected)
        {var method=Type.GetType("Game.FarmWorkbench.FarmDropTarget, Assembly-CSharp",true).GetMethod("EdgeSpeed");Assert.That((float)method.Invoke(null,new object[]{y,400f,40f}),Is.EqualTo(expected).Within(.01));}
        [TestCase(300,400)] [TestCase(1800,1200)]
        public void WindowFitsEvenBelowMinimum(float width,float height)
        {var method=Type.GetType("Game.FarmWorkbench.FarmWorkspaceWindow, Assembly-CSharp",true).GetMethod("ClampSize");var size=(Vector2)method.Invoke(null,new object[]{new Vector2(float.NaN,float.PositiveInfinity),new Vector2(width,height),true});Assert.That(size.x,Is.InRange(Mathf.Min(560,width),width));Assert.That(size.y,Is.InRange(Mathf.Min(780,height),height));}
    }
}
