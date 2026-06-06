using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Colors;
using Archipelago.MultiClient.Net.Converters;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.MessageLog.Parts;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Random = System.Random;
namespace RhythmSproutAPClient;
public class ArchipelagoHandler : MonoBehaviour
{
    public ArchipelagoSession? Session { get; set; }
    
    private string? Server { get; set; }
    public string? Slot { get; set; }
    private string? Password { get; set; }
    public string? seed;
    public bool IsConnected => Session?.Socket.Connected ?? false;
    
    public event System.Action? OnConnected;
    public event Action<string>? OnConnectionFailed;
    public event System.Action? OnDisconnected;
    
    private ConcurrentQueue<long> _locationsToCheck = new ConcurrentQueue<long>();
    private readonly Random _random = new Random();

    public volatile bool connectionFinished;
    public volatile bool connectionSucceeded;
    private readonly bool _queueBreak = false;

    private string? _lastDeath;
    private DateTime _lastDeathTime = DateTime.Now;

    private readonly Dictionary<string, List<string>> _deathMessages = new()
    {
        
    };

    public void CreateSession(string server, string slot, string password)
    {
        if (Server != null)
            return;
        Server = server;
        Slot = slot;
        Password = password;
        _locationsToCheck = new ConcurrentQueue<long>();
        Session = ArchipelagoSessionFactory.CreateSession(Server);
        Session.MessageLog.OnMessageReceived += OnMessageReceived;
        Session.Socket.ErrorReceived += OnError;
        Session.Socket.SocketClosed += OnSocketClosed;
        Session.Items.ItemReceived += ItemReceived;
    }

    public IEnumerator ConnectRoutine()
    {
        APConsole.Instance.Log($"Logging in to {Server} as {Slot}...");
        var connectTask = Session!.ConnectAsync();

        yield return new WaitUntil(() => connectTask.IsCompleted);

        if (connectTask.Exception != null)
        {
            APConsole.Instance.Log(connectTask.Exception.ToString());
            yield break;
        }

        seed = connectTask.Result.SeedName;

        var loginTask = Session?.LoginAsync(
            PluginMain.GameName,
            Slot,
            ItemsHandlingFlags.AllItems,
            new System.Version(0, 6, 5),
            [],
            password: Password
        );
        yield return new WaitUntil(() => loginTask.IsCompleted);
        
        if (loginTask.Exception != null)
        {
            APConsole.Instance.Log(loginTask.Exception.ToString());
        }

        if (loginTask.Result.Successful)
        {
            APConsole.Instance.Log($"Success! Connected to {Server}.");
            var successResult = (LoginSuccessful)loginTask.Result;
            PluginMain.SlotData = new SlotData(successResult.SlotData);

            PluginMain.ArchipelagoHandler.StartCoroutine(RunCheckQueue());
            connectionSucceeded = true;
            connectionFinished = true;
            OnConnected?.Invoke();
            yield break;
        }
        
        connectionSucceeded = false;
        connectionFinished = true;
        if (loginTask.Result != null)
        {
            var failure = (LoginFailure)loginTask.Result;
            var errorMessage = $"Failed to connect to {Server} as {Slot}.";
            errorMessage = failure.Errors.Aggregate(errorMessage, (current, error) => current + $"\n    {error}");
            errorMessage = failure.ErrorCodes.Aggregate(errorMessage, (current, error) => current + $"\n    {error}");
            OnConnectionFailed?.Invoke(errorMessage);
            APConsole.Instance.Log(errorMessage);
        }
        
        APConsole.Instance.Log("Attempting to reconnect...");
    }

    public void Connect()
    {
        StartCoroutine(ConnectRoutine());
    }

    public void Disconnect()
    {
        if (Session == null)
            return;
        StopAllCoroutines();
        Session.Socket.DisconnectAsync();
        Session = null;
        APConsole.Instance.Log("Disconnected from Archipelago.");
    }

    private void OnError(Exception exception, string message)
    {
        APConsole.Instance.Log($"Socket error: {message} - {exception.Message}");
    }

    private void OnSocketClosed(string reason)
    {
        StopAllCoroutines();
        APConsole.Instance.Log($"Socket closed: {reason}");
        OnDisconnected?.Invoke();
    }

    private void ItemReceived(ReceivedItemsHelper helper)
    {
        try
        {
            while (helper.Any())
            {
                var itemIndex = helper.Index;
                var item = helper.DequeueItem();
                //PluginMain.ItemHandler.HandleItem(itemIndex, item);
            }
        }
        catch (Exception ex)
        {
            APConsole.Instance.Log($"[ItemReceived ERROR] {ex}");
            throw;
        }
    }

    public void Release()
    {
        Session?.SetGoalAchieved();
        Session?.SetClientState(ArchipelagoClientState.ClientGoal);
    }

    public void CheckLocations(long[] ids)
    {
        ids.ToList().ForEach(id => _locationsToCheck.Enqueue(id));
    }

    public void CheckLocation(long id)
    {
        if (!IsLocationChecked(id))
            _locationsToCheck.Enqueue(id);
    }

    private IEnumerator RunCheckQueue()
    {
        while (true)
        {
            if (_locationsToCheck.TryDequeue(out var locationId))
            {
                Session?.Locations.CompleteLocationChecks(locationId);
                APConsole.Instance.DebugLog($"Sent location check: {locationId}");
            }
            
            if (_queueBreak)
                yield break;
            yield return new WaitForSeconds(0.1f);
        }
    }

    public bool IsLocationChecked(long id)
    {
        return Session != null && Session.Locations.AllLocationsChecked.Contains(id);
    }

    public int CountLocationsCheckedInRange(long start, long end)
    {
        return Session != null ? Session.Locations.AllLocationsChecked.Count(loc => loc >= start && loc <= end) : 0;
    }
    
    public int CountLocationsCheckedInRange(long start, long end, long delta)
    {
        return Session != null ? Session.Locations.AllLocationsChecked.Count(
            loc=> loc >= start && loc < end && loc % delta == start % delta) : 0;
    }

    public void UpdateTags(List<string> tags)
    {
        var packet = new ConnectUpdatePacket
        {
            Tags = tags.ToArray(),
            ItemsHandling = ItemsHandlingFlags.AllItems
        };
        Session?.Socket.SendPacket(packet);
    }

    private void OnMessageReceived(LogMessage message)
    {
        string messageString;
        if (message.Parts.Any(x => x.Type == MessagePartType.Player) &&
            PluginMain.FilterLog != null &&
            PluginMain.FilterLog.Value &&
            !message.Parts.Any(x => x.Text.Contains(Session!.Players.GetPlayerName(Session.ConnectionInfo.Slot))))
            return;

        if (message.Parts.Length == 1)
        {
            messageString = message.Parts[0].Text;
        }
        else
        {
            var builder = new StringBuilder();
            foreach (var part in message.Parts)
            {
                builder.Append($"{part.Text}");
            }
            
            messageString = builder.ToString();
        }
        
        APConsole.Instance.Log(messageString);
    }

    private void OnPacketReceived(ArchipelagoPacketBase packet)
    {
        switch (packet)
        {
            case BouncePacket bouncePacket:
                BouncePacketReceived(bouncePacket);
                break;
        }
    }

    public ScoutedItemInfo? TryScoutLocation(long locationId, bool createHint = false)
    {
        return Session?.Locations.ScoutLocationsAsync(createHint, locationId)?.Result?.Values.First();
    }

    public void SendDeath(string deathTag)
    {
        APConsole.Instance.DebugLog($"SendDeath called with tag: {deathTag}");
        if (!PluginMain.SlotData?.DeathLink ?? true)
            return;
        var packet = new BouncePacket();
        var now = DateTime.Now;
        
        if (now - _lastDeathTime < TimeSpan.FromSeconds(2))
            return;

        packet.Tags = ["DeathLink"];
        packet.Data = new Dictionary<string, JToken>
        {
            { "time", now.ToUnixTimeStamp() },
            { "source", Slot },
            { "cause", GetDeathMessage(deathTag, Slot) },
        };

        _lastDeathTime = now;
        Session?.Socket.SendPacket(packet);
    }

    private string GetDeathMessage(string deathTag, string? slot)
    {
        var key =  deathTag ?? "";

        if (!_deathMessages.TryGetValue(key, out var list) || list.Count == 0)
        {
            return $"{slot ?? "Player"} died.";
        }
        var message = list[_random.Next(list.Count)];
        return $"{slot ?? "Player"} {message}";
    }

    private void BouncePacketReceived(BouncePacket packet)
    {
        if (PluginMain.SlotData?.DeathLink ?? false)
            ProcessBouncePacket(packet, "DeathLink", ref _lastDeath, (source, data) =>
                HandleDeathLink(source, data["cause"]?.ToString() ?? "Unknown"));
    }

    private static void ProcessBouncePacket(BouncePacket packet, string tag, ref string? lastTime,
        Action<string, Dictionary<string, JToken>> handler)
    {
        if (!packet.Tags.Contains(tag)) return;
        if (!packet.Data.TryGetValue("time", out var timeObj))
            return;
        if (lastTime == timeObj.ToString())
            return;
        lastTime = timeObj.ToString();
        if (!packet.Data.TryGetValue("source", out var sourceObj))
            return;
        var source = sourceObj?.ToString() ?? "Unknown";
        if (packet.Data.TryGetValue("cause", out var causeObj))
        {
            var cause = causeObj?.ToString() ?? "Unknown";
            APConsole.Instance.DebugLog($"Received Bounce Packet with Tag: {tag} :: {cause}");
        }

        handler(source, packet.Data);
    }

    private void HandleDeathLink(string source, string cause)
    {
        if (!PluginMain.SlotData?.DeathLink ?? true)
            return;
        APConsole.Instance.DebugLog(cause);
        if (source == Slot)
            return;
        Kill();
    }

    public void Kill()
    {
        
    }
    
    private void OnDestroy() { Session!.Socket.ErrorReceived -= OnError; }
}