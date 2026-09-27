using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Lets a program on this machine look at and play the running game: the CozyQuest MCP server
    /// (Tools/cozyquest_mcp.py), which an AI assistant talks to. It listens on 127.0.0.1 only (port 47777, or
    /// COZYQUEST_PORT), one JSON request a line — {"id":1,"cmd":"state","args":{…}} — and answers each with one JSON line
    /// — {"id":1,"ok":true,"result":…} or {"id":1,"ok":false,"error":"…"}. The work is done on the main thread by
    /// <see cref="BridgeCommands"/>, over as many frames as it takes (a walk, a swing, a screenshot).
    ///
    /// It starts by itself in the editor (unless CozyQuest → Game bridge for AI has turned it off) and in development
    /// builds; a release build needs -cozyquest-bridge on its command line; COZYQUEST_BRIDGE=0 turns it off anywhere. While it is on, the game keeps running when its window is not in
    /// front, so an assistant can play while its own window is. It lives outside the scene and survives loading a save.</summary>
    public sealed class GameBridge : MonoBehaviour
    {
        public const int DefaultPort = 47777;
        sealed class Job
        {
            public string request, answer;
            public readonly ManualResetEventSlim done = new ManualResetEventSlim(false);
        }
        readonly ConcurrentQueue<Job> jobs = new ConcurrentQueue<Job>();
        TcpListener listener;
        Thread acceptor;
        volatile bool running;
        float retryAt;
        bool background;
        public static GameBridge Active { get; private set; }
        public int Port { get; private set; }
        public bool Listening => running;
        /// <summary>Requests answered since the game started.</summary>
        public int Answered { get; private set; }

        // ---- What the wanderer has been told (the tool line), and when, for the assistant to read back.
        public struct Note { public int index; public float time; public string clock, text; }
        readonly List<Note> notes = new List<Note>();
        int noteCount;
        string lastMessage = "";
        public IReadOnlyList<Note> Notes => notes;
        public int NoteCount => noteCount;

        /// <summary>In the editor, this file turns the bridge off (CozyQuest → Game bridge for AI: on or off).</summary>
        public static string OffInEditor => Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Library", "CozyQuestBridge.off");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Active || !Wanted) return;
            var go = new GameObject("Game bridge");
            DontDestroyOnLoad(go);
            go.AddComponent<GameBridge>();
        }
        static bool Wanted
        {
            get
            {
                if (Environment.GetEnvironmentVariable("COZYQUEST_BRIDGE") == "0") return false;
                if (Application.isEditor) return !File.Exists(OffInEditor);
                if (Debug.isDebugBuild) return true;
                return Array.IndexOf(Environment.GetCommandLineArgs(), "-cozyquest-bridge") >= 0;
            }
        }

        void Awake()
        {
            Active = this;
            Port = int.TryParse(Environment.GetEnvironmentVariable("COZYQUEST_PORT"), out int port) && port > 0 ? port : DefaultPort;
            // The game goes on while another window is in front, so the assistant's requests are answered.
            background = Application.runInBackground;
            Application.runInBackground = true;
            Listen();
        }
        void Listen()
        {
            try
            {
                listener = new TcpListener(IPAddress.Loopback, Port);
                listener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                listener.Start();
                running = true;
                acceptor = new Thread(Accept) { IsBackground = true, Name = "CozyQuest game bridge" };
                acceptor.Start();
                Debug.Log("CozyQuest: game bridge listening on 127.0.0.1:" + Port + " (Tools/cozyquest_mcp.py)");
            }
            catch (Exception e)
            {
                // Another copy of the game has the port: try again now and then.
                listener = null; running = false; retryAt = Time.realtimeSinceStartup + 5f;
                Debug.LogWarning("CozyQuest: the game bridge could not listen on port " + Port + " (" + e.Message + "); trying again shortly.");
            }
        }
        void OnDestroy()
        {
            running = false;
            try { listener?.Stop(); } catch (Exception) { }
            while (jobs.TryDequeue(out Job job)) { job.answer = Error(null, "The game is closing."); job.done.Set(); }
            Application.runInBackground = background;
            if (Active == this) Active = null;
        }

        // ---- Off the main thread: connections, and a line at a time from each.
        void Accept()
        {
            while (running)
            {
                TcpClient client;
                try { client = listener.AcceptTcpClient(); }
                catch (Exception) { if (!running) return; continue; }
                new Thread(() => Serve(client)) { IsBackground = true, Name = "CozyQuest bridge client" }.Start();
            }
        }
        void Serve(TcpClient client)
        {
            try
            {
                using (client)
                using (NetworkStream stream = client.GetStream())
                using (var reader = new StreamReader(stream, new UTF8Encoding(false)))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" })
                {
                    string line;
                    while (running && (line = reader.ReadLine()) != null)
                    {
                        if (line.Trim().Length == 0) continue;
                        var job = new Job { request = line };
                        jobs.Enqueue(job);
                        if (!job.done.Wait(TimeSpan.FromSeconds(240)))
                            job.answer = Error(null, "The game did not answer in time. Is it paused, or stopped?");
                        writer.WriteLine(job.answer);
                    }
                }
            }
            catch (Exception) { /* The other end hung up. */ }
        }

        // ---- On the main thread.
        void Update()
        {
            if (!running && listener == null && Time.realtimeSinceStartup >= retryAt) Listen();
            Remember();
            while (jobs.TryDequeue(out Job job)) StartCoroutine(Answer(job));
        }
        void Remember()
        {
            PlayerToolbelt belt = BridgeCommands.Belt;
            string message = belt ? belt.Message : "";
            if (string.IsNullOrEmpty(message) || message == lastMessage) { if (string.IsNullOrEmpty(message)) lastMessage = ""; return; }
            lastMessage = message;
            VillageClock clock = VillageClock.Active;
            notes.Add(new Note { index = ++noteCount, time = Time.realtimeSinceStartup, clock = clock ? clock.Clock : "", text = VillageKeys.Say(message) });
            if (notes.Count > 60) notes.RemoveAt(0);
        }
        IEnumerator Answer(Job job)
        {
            object id = null, result = null;
            string cmd;
            Dictionary<string, object> args;
            try
            {
                if (!(BridgeJson.Parse(job.request) is Dictionary<string, object> request)) throw new BridgeError("A request is a JSON object.");
                request.TryGetValue("id", out id);
                cmd = request.TryGetValue("cmd", out object c) ? c as string : null;
                args = request.TryGetValue("args", out object a) && a is Dictionary<string, object> d ? d : new Dictionary<string, object>();
                if (string.IsNullOrEmpty(cmd)) throw new BridgeError("A request needs a \"cmd\".");
            }
            catch (Exception e) { Finish(job, Error(id, e.Message)); yield break; }
            IEnumerator work = BridgeCommands.Run(cmd, args, value => result = value);
            // Walked by hand, so an exception anywhere in a command becomes its answer instead of stopping the game.
            while (true)
            {
                object step;
                try
                {
                    if (!work.MoveNext()) break;
                    step = work.Current;
                }
                catch (BridgeError e) { Finish(job, Error(id, e.Message)); yield break; }
                catch (Exception e) { Finish(job, Error(id, cmd + " failed: " + e.GetType().Name + ": " + e.Message)); yield break; }
                yield return step;
            }
            Answered++;
            Finish(job, BridgeJson.Write(new Dictionary<string, object> { { "id", id }, { "ok", true }, { "result", result } }));
        }
        static void Finish(Job job, string answer) { job.answer = answer; job.done.Set(); }
        static string Error(object id, string message) => BridgeJson.Write(new Dictionary<string, object> { { "id", id }, { "ok", false }, { "error", message } });
    }

    /// <summary>A request the game cannot carry out, and why, in words for the assistant.</summary>
    public sealed class BridgeError : Exception { public BridgeError(string message) : base(message) { } }
}
