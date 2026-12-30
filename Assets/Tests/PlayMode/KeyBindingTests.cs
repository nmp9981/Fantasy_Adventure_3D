using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Fantasy.Player;
using Fantasy.UI;

namespace Fantasy.Tests
{
    public class KeyBindingTests
    {
        string _saved;

        // 키 배치는 이 컴퓨터에 남으므로 테스트 뒤에 되돌린다.
        [SetUp]
        public void Keep()
        {
            _saved = PlayerPrefs.HasKey(KeyBindings.PrefKey) ? PlayerPrefs.GetString(KeyBindings.PrefKey) : null;
            KeyBindings.ResetToDefault();
        }

        [TearDown]
        public void Restore()
        {
            if (_saved == null) PlayerPrefs.DeleteKey(KeyBindings.PrefKey);
            else PlayerPrefs.SetString(KeyBindings.PrefKey, _saved);
            KeyBindings.Reload();
        }

        [Test]
        public void Defaults_AreZXCV_AndOneActionStaysOnOneKey()
        {
            Assert.AreEqual(Key.Z, KeyBindings.KeyOf(KeyBindings.Skill(0)));
            Assert.AreEqual(Key.V, KeyBindings.KeyOf(KeyBindings.Skill(3)));
            Assert.IsTrue(KeyBindings.Set(Key.F, KeyBindings.Skill(0)));
            Assert.IsNull(KeyBindings.Get(Key.Z), "옮기면 원래 키는 빈다");
            KeyBindings.Reload();
            Assert.AreEqual(KeyBindings.Skill(0), KeyBindings.Get(Key.F), "바꾼 배치는 남는다");
            Assert.IsFalse(KeyBindings.Set(Key.W, KeyBindings.Skill(0)), "월드맵 키에는 놓을 수 없다");
        }

        [Test]
        public void DragAndDrop_PutsMovesAndRemoves()
        {
            var panel = KeyWindow.PanelRect(1920f);
            var potion = KeyBindings.Potion("red_potion");
            KeyWindow.Pick(potion); KeyWindow.Drop(panel, KeyWindow.KeyRect(panel, Key.Delete).center);
            Assert.AreEqual(potion, KeyBindings.Get(Key.Delete));
            KeyWindow.Pick(potion); KeyWindow.Drop(panel, KeyWindow.KeyRect(panel, Key.Digit1).center);
            Assert.AreEqual(potion, KeyBindings.Get(Key.Digit1));
            Assert.IsNull(KeyBindings.Get(Key.Delete));
            KeyWindow.Pick(potion); KeyWindow.Drop(panel, new Vector2(5f, 5f));
            Assert.AreEqual(Key.None, KeyBindings.KeyOf(potion), "키 밖에 놓으면 빠진다");
            Assert.IsNull(KeyWindow.Dragging);
        }

        [Test]
        public void EveryBindableKey_HasItsOwnPlaceInTheWindow()
        {
            var panel = KeyWindow.PanelRect(1920f);
            for (int i = 0; i < KeyBindings.Bindable.Length; i++)
            {
                var a = KeyWindow.KeyRect(panel, KeyBindings.Bindable[i]);
                Assert.Greater(a.width, 0f, KeyBindings.Bindable[i] + " 자리가 없다");
                for (int j = i + 1; j < KeyBindings.Bindable.Length; j++)
                    Assert.IsFalse(a.Overlaps(KeyWindow.KeyRect(panel, KeyBindings.Bindable[j])), KeyBindings.Bindable[i] + "/" + KeyBindings.Bindable[j]);
            }
        }
    }
}
