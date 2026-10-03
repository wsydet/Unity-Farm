using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Game.FarmM1.Tests
{
    public sealed class FarmSaveStoreTests
    {
        private string _directory;
        private Type _storeType, _saveType;
        private object _store;
        [SetUp] public void Setup()
        {
            _directory=Path.Combine(Path.GetTempPath(),"UnityFarm-save-tests-"+Guid.NewGuid().ToString("N"));
            _storeType=Type.GetType("Game.FarmGameplay.FarmSaveStore, Assembly-CSharp",true);
            _saveType=Type.GetType("Game.FarmGameplay.FarmPlayerSave, Assembly-CSharp",true);
            _store=Activator.CreateInstance(_storeType,_directory);
        }
        [TearDown] public void Cleanup() { if(Directory.Exists(_directory)) Directory.Delete(_directory,true); }
        private object Record(long coins) => JsonUtility.FromJson("{\"version\":2,\"world\":{\"version\":2,\"coins\":"+coins+"},\"program\":{\"version\":1}}",_saveType);
        private void Write(int slot,long coins) => _storeType.GetMethod("Write").Invoke(_store,new[]{(object)slot,Record(coins)});
        private bool Read(int slot,out object save)
        {
            object[] args={slot,null,null}; bool success=(bool)_storeType.GetMethod("TryRead").Invoke(_store,args); save=args[1]; return success;
        }
        [Test] public void FiveSlotsAreIndependent_AndOutOfRangeIsRejected()
        {
            for(int i=0;i<5;i++) Write(i,i*10);
            for(int i=0;i<5;i++) { Assert.That(Read(i,out var save)); StringAssert.Contains("\"coins\":"+i*10,JsonUtility.ToJson(save)); }
            var error=Assert.Throws<TargetInvocationException>(()=>Write(5,100)); Assert.That(error.InnerException,Is.TypeOf<ArgumentOutOfRangeException>());
        }
        [Test] public void CorruptNewestFileRecoversPreviousBackupWithoutTouchingOtherSlots()
        {
            Write(0,10); Write(0,20); Write(1,30);
            File.WriteAllText(Path.Combine(_directory,"slot-1.json"),"partial write");
            Assert.That(Read(0,out var recovered)); StringAssert.Contains("\"coins\":10",JsonUtility.ToJson(recovered));
            Assert.That(Read(1,out var other)); StringAssert.Contains("\"coins\":30",JsonUtility.ToJson(other));
        }
        [Test] public void MissingAndCorruptSlotsAreNotValidSaves()
        {
            Assert.That(Read(0,out _),Is.False); Write(0,10);
            File.WriteAllText(Path.Combine(_directory,"slot-1.json"),"{}"); Assert.That(Read(0,out _),Is.False);
        }
    }
}
