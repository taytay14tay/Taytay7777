using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using UnityEngine.XR;
using GorillaLocomotion;
using Photon.Pun;

[assembly: MelonInfo(typeof(MonkeMenu.Mod), "MonkeMenu", "1.0.0", "you")]
[assembly: MelonGame("Another Axiom", "Gorilla Tag")]

namespace MonkeMenu
{
    public class Mod : MelonMod
    {
        // ---- Меню ----
        private GameObject menuRoot;
        private readonly List<Button> buttons = new List<Button>();
        private bool menuOpen;
        private bool wasMenuPressed;
        private float lastPressTime;

        // ---- Состояния функций ----
        private bool speedOn;
        private bool platformsOn;
        private bool flyOn;

        private GameObject leftPlatform, rightPlatform;

        private class Button
        {
            public GameObject Obj;
            public Renderer Rend;
            public string Name;
            public System.Action<bool> OnToggle;
            public bool State;
        }

        // Меню работает ТОЛЬКО в приватной комнате
        private static bool InPrivateRoom =>
            PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null && !PhotonNetwork.CurrentRoom.IsVisible;

        public override void OnUpdate()
        {
            var player = Player.Instance;
            if (player == null) return;

            if (!InPrivateRoom)
            {
                if (menuOpen) CloseMenu();
                ResetAll(player);
                return;
            }

            // Кнопка Y/B на левом контроллере открывает меню
            InputDevices.GetDeviceAtXRNode(XRNode.LeftHand)
                .TryGetFeatureValue(CommonUsages.secondaryButton, out bool pressed);
            if (pressed && !wasMenuPressed)
            {
                if (menuOpen) CloseMenu(); else OpenMenu(player);
            }
            wasMenuPressed = pressed;

            if (menuOpen) HandleButtons(player);

            ApplySpeed(player);
            ApplyPlatforms(player);
            ApplyFly(player);
        }

        // ---------- Построение меню ----------
        private void OpenMenu(Player player)
        {
            menuOpen = true;
            menuRoot = new GameObject("MonkeMenuRoot");
            menuRoot.transform.SetParent(player.leftControllerTransform, false);
            menuRoot.transform.localPosition = new Vector3(0f, 0.1f, 0.05f);
            menuRoot.transform.localRotation = Quaternion.Euler(60f, 0f, 0f);

            buttons.Clear();
            AddButton("Speed", 0, on => speedOn = on);
            AddButton("Platforms", 1, on => platformsOn = on);
            AddButton("Fly", 2, on => flyOn = on);
        }

        private void AddButton(string name, int index, System.Action<bool> onToggle)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(menuRoot.transform, false);
            go.transform.localScale = new Vector3(0.09f, 0.02f, 0.03f);
            go.transform.localPosition = new Vector3(0f, 0f, index * 0.04f);

            var b = new Button { Obj = go, Rend = go.GetComponent<Renderer>(), Name = name, OnToggle = onToggle };
            b.Rend.material.color = Color.red;
            buttons.Add(b);
        }

        private void CloseMenu()
        {
            menuOpen = false;
            if (menuRoot != null) Object.Destroy(menuRoot);
            buttons.Clear();
        }

        // Нажатие: касаешься кнопки пальцем правой руки
        private void HandleButtons(Player player)
        {
            Vector3 finger = player.rightControllerTransform.position + player.rightControllerTransform.forward * 0.05f;
            foreach (var b in buttons)
            {
                if (Vector3.Distance(finger, b.Obj.transform.position) < 0.035f && Time.time - lastPressTime > 0.4f)
                {
                    lastPressTime = Time.time;
                    b.State = !b.State;
                    b.Rend.material.color = b.State ? Color.green : Color.red;
                    b.OnToggle(b.State);
                }
            }
        }

        // ---------- Функции ----------
        private void ApplySpeed(Player player)
        {
            // Значения по умолчанию в игре: jumpMultiplier ~1.1, maxJumpSpeed ~6.5 (зависит от версии)
            player.maxJumpSpeed = speedOn ? 10f : 6.5f;
            player.jumpMultiplier = speedOn ? 1.4f : 1.1f;
        }

        private void ApplyPlatforms(Player player)
        {
            if (!platformsOn)
            {
                DestroyPlatforms();
                return;
            }
            UpdatePlatform(ref leftPlatform, player.leftControllerTransform, XRNode.LeftHand);
            UpdatePlatform(ref rightPlatform, player.rightControllerTransform, XRNode.RightHand);
        }

        private void UpdatePlatform(ref GameObject platform, Transform hand, XRNode node)
        {
            InputDevices.GetDeviceAtXRNode(node).TryGetFeatureValue(CommonUsages.gripButton, out bool grip);
            if (grip && platform == null)
            {
                platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
                platform.transform.localScale = new Vector3(0.3f, 0.02f, 0.3f);
                platform.transform.position = hand.position - hand.up * 0.03f;
                platform.transform.rotation = hand.rotation;
                platform.layer = LayerMask.NameToLayer("Gorilla Object");
            }
            else if (!grip && platform != null)
            {
                Object.Destroy(platform);
                platform = null;
            }
        }

        private void DestroyPlatforms()
        {
            if (leftPlatform != null) Object.Destroy(leftPlatform);
            if (rightPlatform != null) Object.Destroy(rightPlatform);
            leftPlatform = rightPlatform = null;
        }

        private void ApplyFly(Player player)
        {
            if (!flyOn) return;
            InputDevices.GetDeviceAtXRNode(XRNode.RightHand)
                .TryGetFeatureValue(CommonUsages.primaryButton, out bool a);
            if (a)
            {
                var rb = player.GetComponent<Rigidbody>();
                if (rb != null) rb.velocity = player.rightControllerTransform.forward * 8f;
            }
        }

        private void ResetAll(Player player)
        {
            speedOn = platformsOn = flyOn = false;
            player.maxJumpSpeed = 6.5f;
            player.jumpMultiplier = 1.1f;
            DestroyPlatforms();
        }
    }
}

