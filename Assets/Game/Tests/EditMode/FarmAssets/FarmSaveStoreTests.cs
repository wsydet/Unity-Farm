using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Game.FarmWorkbench.Tests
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
        [Test] public void PlayTimeAndLevelRoundTrip_OldSaveStartsAtZeroTime()
        {
            var record = Record(0);
            _saveType.GetField("playSeconds").SetValue(record, 90061.5d);
            _saveType.GetField("automationLevel").SetValue(record, 4);
            _storeType.GetMethod("Write").Invoke(_store, new[] { (object)0, record });
            Assert.That(Read(0, out var saved));
            Assert.That(_saveType.GetField("playSeconds").GetValue(saved), Is.EqualTo(90061.5d));
            Assert.That(_saveType.GetField("automationLevel").GetValue(saved), Is.EqualTo(4));
            Write(1, 0);
            Assert.That(Read(1, out var old));
            Assert.That(_saveType.GetField("playSeconds").GetValue(old), Is.EqualTo(0d));
        }
        [Test] public void LearningFactsAndSeenTutorialSurviveReload_AndInvalidLevelsAreRejected()
        {
            var record = Record(0);
            var field = _saveType.GetField("learning");
            _saveType.GetField("learningVersion").SetValue(record, 1);
            field.SetValue(record, JsonUtility.FromJson("{\"completed\":1,\"seenLevel\":2,\"firstHarvests\":1,\"firstFunctionMoved\":true}", field.FieldType));
            _saveType.GetField("automationLevel").SetValue(record, 2);
            _storeType.GetMethod("Write").Invoke(_store, new[] { (object)0, record });
            Assert.That(Read(0, out var restored));
            var facts = field.GetValue(restored);
            Assert.That(field.FieldType.GetField("firstHarvests").GetValue(facts), Is.EqualTo(1));
            Assert.That(field.FieldType.GetField("firstFunctionMoved").GetValue(facts), Is.True);
            Assert.That(field.FieldType.GetProperty("NeedsTutorial").GetValue(facts), Is.False);
            field.FieldType.GetField("completed").SetValue(facts, 7);
            _storeType.GetMethod("Write").Invoke(_store, new[] { (object)1, restored });
            Assert.That(Read(1, out _), Is.False);
            Write(2, 0); Assert.That(Read(2, out var legacy));
            Assert.That(_saveType.GetField("learningVersion").GetValue(legacy), Is.Zero);
        }
    }
}
