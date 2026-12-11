using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TheRPS.Networking
{
    public struct ChatMessage
    {
        public string Sender;
        public string Text;

        public ulong SenderId;
    }

    public static class ChatService
    {
        public const int MaxMessageLength = 120;
        public const int MaxHistory = 60;

        private const string ToServer = "rps.chat.toServer";
        private const string ToClients = "rps.chat.toClients";
        private const string TypingToServer = "rps.chat.typingToServer";
        private const string TypingToClients = "rps.chat.typingToClients";

        private const float TypingRepeatSeconds = 2f;

        private const float TypingTimeoutSeconds = 5f;

        private static readonly Dictionary<ulong, (string name, float until)> typing = new Dictionary<ulong, (string, float)>();
        private static bool localTypingSent;
        private static float localTypingSentAt;

        private static readonly List<ChatMessage> history = new List<ChatMessage>();
        private static CustomMessagingManager registeredOn;
        private static NetworkManager registeredManager;

        public static event Action<ChatMessage> MessageReceived;

        public static bool IsTyping { get; set; }

        public static IReadOnlyList<ChatMessage> History => history;

        public static bool IsConnected
        {
            get
            {
                NetworkManager manager = NetworkManager.Singleton;
                return manager != null && manager.IsListening && (manager.IsServer || manager.IsConnectedClient);
            }
        }

        public static void EnsureRegistered()
        {
            NetworkManager manager = NetworkManager.Singleton;
            CustomMessagingManager messaging = manager != null && manager.IsListening ? manager.CustomMessagingManager : null;
            if (messaging == registeredOn) return;

            Unregister();
            if (messaging == null)
            {
                if (!IsConnected)
                {
                    history.Clear();
                    typing.Clear();
                    localTypingSent = false;
                }
                return;
            }

            messaging.RegisterNamedMessageHandler(ToServer, OnMessageToServer);
            messaging.RegisterNamedMessageHandler(ToClients, OnMessageToClients);
            messaging.RegisterNamedMessageHandler(TypingToServer, OnTypingToServer);
            messaging.RegisterNamedMessageHandler(TypingToClients, OnTypingToClients);
            registeredOn = messaging;
            registeredManager = manager;
        }

        private static void Unregister()
        {
            if (registeredOn == null) return;
            try
            {
                registeredOn.UnregisterNamedMessageHandler(ToServer);
                registeredOn.UnregisterNamedMessageHandler(ToClients);
                registeredOn.UnregisterNamedMessageHandler(TypingToServer);
                registeredOn.UnregisterNamedMessageHandler(TypingToClients);
            }
            catch (Exception)
            {
            }

            registeredOn = null;
            registeredManager = null;
        }

        public static bool Send(string sender, string text)
        {
            text = Clean(text, MaxMessageLength);
            sender = Clean(sender, NetworkBootstrap.MaxNameLength);
            if (text.Length == 0) return false;

            EnsureRegistered();
            NetworkManager manager = registeredManager;
            if (manager == null || !IsConnected) return false;

            if (manager.IsServer)
            {
                Broadcast(manager, new ChatMessage { Sender = sender, Text = text, SenderId = manager.LocalClientId });
                return true;
            }

            using (var writer = new FastBufferWriter(1024, Allocator.Temp))
            {
                writer.WriteValueSafe(sender);
                writer.WriteValueSafe(text);
                manager.CustomMessagingManager.SendNamedMessage(ToServer, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }

            return true;
        }

        private static void OnMessageToServer(ulong senderId, FastBufferReader reader)
        {
            NetworkManager manager = registeredManager;
            if (manager == null || !manager.IsServer) return;

            reader.ReadValueSafe(out string sender);
            reader.ReadValueSafe(out string text);
            text = Clean(text, MaxMessageLength);
            if (text.Length == 0) return;

            Broadcast(manager, new ChatMessage { Sender = Clean(sender, NetworkBootstrap.MaxNameLength), Text = text, SenderId = senderId });
        }

        private static void Broadcast(NetworkManager manager, ChatMessage message)
        {
            Add(message);

            using (var writer = new FastBufferWriter(1024, Allocator.Temp))
            {
                writer.WriteValueSafe(message.Sender);
                writer.WriteValueSafe(message.Text);
                writer.WriteValueSafe(message.SenderId);
                foreach (ulong client in manager.ConnectedClientsIds)
                {
                    if (client == manager.LocalClientId) continue;
                    manager.CustomMessagingManager.SendNamedMessage(ToClients, client, writer, NetworkDelivery.ReliableSequenced);
                }
            }
        }

        private static void OnMessageToClients(ulong senderId, FastBufferReader reader)
        {
            NetworkManager manager = registeredManager;
            if (manager == null || manager.IsServer || senderId != NetworkManager.ServerClientId) return;

            reader.ReadValueSafe(out string sender);
            reader.ReadValueSafe(out string text);
            reader.ReadValueSafe(out ulong from);
            Add(new ChatMessage { Sender = sender, Text = Clean(text, MaxMessageLength), SenderId = from });
        }

        public static bool IsClientTyping(ulong clientId) =>
            typing.TryGetValue(clientId, out var entry) && Time.unscaledTime < entry.until;

        public static bool IsNameTyping(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var entry in typing.Values)
            {
                if (Time.unscaledTime < entry.until && string.Equals(entry.name, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public static void SetLocalTyping(bool isTyping, string name)
        {
            NetworkManager manager = registeredManager;
            if (manager == null || !IsConnected)
            {
                localTypingSent = false;
                return;
            }

            bool changed = isTyping != localTypingSent;
            bool repeat = isTyping && Time.unscaledTime - localTypingSentAt > TypingRepeatSeconds;
            if (!changed && !repeat) return;

            localTypingSent = isTyping;
            localTypingSentAt = Time.unscaledTime;
            name = Clean(name, NetworkBootstrap.MaxNameLength);

            if (manager.IsServer)
            {
                BroadcastTyping(manager, manager.LocalClientId, name, isTyping);
                return;
            }

            SetTyping(manager.LocalClientId, name, isTyping);
            using (var writer = new FastBufferWriter(128, Allocator.Temp))
            {
                writer.WriteValueSafe(name);
                writer.WriteValueSafe(isTyping);
                manager.CustomMessagingManager.SendNamedMessage(TypingToServer, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
            }
        }

        private static void OnTypingToServer(ulong senderId, FastBufferReader reader)
        {
            NetworkManager manager = registeredManager;
            if (manager == null || !manager.IsServer) return;

            reader.ReadValueSafe(out string name);
            reader.ReadValueSafe(out bool isTyping);
            BroadcastTyping(manager, senderId, Clean(name, NetworkBootstrap.MaxNameLength), isTyping);
        }

        private static void BroadcastTyping(NetworkManager manager, ulong clientId, string name, bool isTyping)
        {
            SetTyping(clientId, name, isTyping);

            using (var writer = new FastBufferWriter(128, Allocator.Temp))
            {
                writer.WriteValueSafe(clientId);
                writer.WriteValueSafe(name);
                writer.WriteValueSafe(isTyping);
                foreach (ulong client in manager.ConnectedClientsIds)
                {
                    if (client == manager.LocalClientId || client == clientId) continue;
                    manager.CustomMessagingManager.SendNamedMessage(TypingToClients, client, writer, NetworkDelivery.ReliableSequenced);
                }
            }
        }

        private static void OnTypingToClients(ulong senderId, FastBufferReader reader)
        {
            NetworkManager manager = registeredManager;
            if (manager == null || manager.IsServer || senderId != NetworkManager.ServerClientId) return;

            reader.ReadValueSafe(out ulong clientId);
            reader.ReadValueSafe(out string name);
            reader.ReadValueSafe(out bool isTyping);
            SetTyping(clientId, name, isTyping);
        }

        private static void SetTyping(ulong clientId, string name, bool isTyping)
        {
            if (isTyping) typing[clientId] = (name, Time.unscaledTime + TypingTimeoutSeconds);
            else typing.Remove(clientId);
        }

        public static string TypingDots(float time)
        {
            int count = 1 + (int)(time * 3f) % 3;
            return count == 1 ? ".<alpha=#30>..</alpha>" : count == 2 ? "..<alpha=#30>.</alpha>" : "...";
        }

        private static void Add(ChatMessage message)
        {
            typing.Remove(message.SenderId);
            history.Add(message);
            if (history.Count > MaxHistory) history.RemoveAt(0);
            MessageReceived?.Invoke(message);
        }

        private static string Clean(string value, int maxLength)
        {
            value = (value ?? string.Empty).Replace('\n', ' ').Replace('\r', ' ').Trim();
            return value.Length > maxLength ? value.Substring(0, maxLength) : value;
        }
    }
}
