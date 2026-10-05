using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.FarmWorkbench.Tests
{
    public sealed class FarmSaveMenuAssetTests
    {
        [Test] public void FormalMenuCreatesActualLogicAndOpensFiveSlotModal()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameResource/Resources/UI/Module/Farm/Prefabs/EUIFarmSaveMenuItem.prefab");
            Assert.That(prefab,Is.Not.Null);
            var instance=UnityEngine.Object.Instantiate(prefab); object item=null;
            try
            {
                var factory=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Ember.UIExtension.EUIItemFactory")).First(t=>t!=null);
                object[] args={instance,null,null};
                Assert.That((bool)factory.GetMethod("TryCreate").Invoke(null,args),Is.True,args[2] as string);
                item=args[1]; item.GetType().GetMethod("BeginUse").Invoke(item,new object[]{null});
                var logic=item.GetType().GetProperty("Logic").GetValue(item);
                logic.GetType().GetMethod("NewGame").Invoke(logic,null);
                Assert.That(instance.transform.Find("Modal").gameObject.activeSelf,Is.True);
                for(int i=0;i<5;i++) Assert.That(instance.transform.Find("Modal/Window/Slot"+i),Is.Not.Null);
                Assert.That(instance.transform.Find("Modal/Window/Confirm").gameObject.activeSelf,Is.False);
            }
            finally { if(item is IDisposable disposable) disposable.Dispose(); UnityEngine.Object.DestroyImmediate(instance); }
        }
    }
}
