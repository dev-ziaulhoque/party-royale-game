using System;
using System.IO;
using PartyRoyale.Core;

namespace PartyRoyale.Net
{
    public enum MsgType : byte
    {
        Hello = 1,       // client → host: name, skin colour
        Roster = 2,      // host → all: seats
        MatchStart = 3,  // host → all: mode, rounds, team size
        RoundStart = 4,  // host → all: round index, game, seed
        Go = 5,          // host → all: intro finished, start playing
        Input = 6,       // client → host
        State = 7,       // host → all (unreliable)
        RoundEnd = 8,    // host → all: standings
        Advance = 9,     // host → all: next intro / final
        MatchEnd = 10,   // host → all
        Reset = 11,      // host → all: round restarted (host change / seat takeover)
        Bye = 12,        // host → all: host is leaving
    }

    public struct SeatInfo
    {
        public int Seat;
        public int Peer;       // -1 = bot
        public string Name;
        public string ColorHex;
        public bool IsBot;
    }

    /// <summary>Binary encode/decode for every message. Pure C#, unit tested.</summary>
    public static class NetCodec
    {
        public static byte[] Hello(string name, string colorHex) => Build(MsgType.Hello, w => { w.Write(name ?? ""); w.Write(colorHex ?? ""); });

        public static void ReadHello(byte[] d, out string name, out string color)
        {
            using var r = Open(d);
            name = r.ReadString(); color = r.ReadString();
        }

        public static byte[] Roster(SeatInfo[] seats) => Build(MsgType.Roster, w =>
        {
            w.Write((byte)seats.Length);
            foreach (var s in seats) { w.Write((byte)s.Seat); w.Write((sbyte)s.Peer); w.Write(s.Name ?? ""); w.Write(s.ColorHex ?? ""); w.Write(s.IsBot); }
        });

        public static SeatInfo[] ReadRoster(byte[] d)
        {
            using var r = Open(d);
            var seats = new SeatInfo[r.ReadByte()];
            for (int i = 0; i < seats.Length; i++)
                seats[i] = new SeatInfo { Seat = r.ReadByte(), Peer = r.ReadSByte(), Name = r.ReadString(), ColorHex = r.ReadString(), IsBot = r.ReadBoolean() };
            return seats;
        }

        public static byte[] MatchStart(GameMode mode, int teamSize, MiniGameId[] rounds) => Build(MsgType.MatchStart, w =>
        {
            w.Write((byte)mode); w.Write((byte)teamSize); w.Write((byte)rounds.Length);
            foreach (var g in rounds) w.Write((byte)g);
        });

        public static void ReadMatchStart(byte[] d, out GameMode mode, out int teamSize, out MiniGameId[] rounds)
        {
            using var r = Open(d);
            mode = (GameMode)r.ReadByte(); teamSize = r.ReadByte();
            rounds = new MiniGameId[r.ReadByte()];
            for (int i = 0; i < rounds.Length; i++) rounds[i] = (MiniGameId)r.ReadByte();
        }

        public static byte[] RoundStart(int roundIndex, int seed) => Build(MsgType.RoundStart, w => { w.Write((byte)roundIndex); w.Write(seed); });
        public static void ReadRoundStart(byte[] d, out int roundIndex, out int seed) { using var r = Open(d); roundIndex = r.ReadByte(); seed = r.ReadInt32(); }

        public static byte[] Go(int roundIndex) => Build(MsgType.Go, w => w.Write((byte)roundIndex));
        public static int ReadGo(byte[] d) { using var r = Open(d); return r.ReadByte(); }

        public static byte[] Input(int seat, SeatInput input) => Build(MsgType.Input, w =>
        {
            w.Write((byte)seat); w.Write(input.TargetX); w.Write(input.TargetY); w.Write(input.Boost); w.Write(input.HasTarget);
        });

        public static void ReadInput(byte[] d, out int seat, out SeatInput i)
        {
            using var r = Open(d);
            seat = r.ReadByte();
            i = new SeatInput { TargetX = r.ReadSingle(), TargetY = r.ReadSingle(), Boost = r.ReadBoolean(), HasTarget = r.ReadBoolean() };
        }

        public static byte[] State(int roundIndex, float[] state, int count) => Build(MsgType.State, w =>
        {
            w.Write((byte)roundIndex); w.Write((ushort)count);
            for (int i = 0; i < count; i++) w.Write(state[i]);
        });

        /// <summary>Reads a state message into <paramref name="state"/>; returns the round index, or -1 when the size does not match.</summary>
        public static int ReadState(byte[] d, float[] state)
        {
            using var r = Open(d);
            int round = r.ReadByte();
            int count = r.ReadUInt16();
            if (count != state.Length) return -1;
            for (int i = 0; i < count; i++) state[i] = r.ReadSingle();
            return round;
        }

        public static byte[] RoundEnd(int roundIndex, int[] standings) => Build(MsgType.RoundEnd, w =>
        {
            w.Write((byte)roundIndex); w.Write((byte)standings.Length);
            foreach (int s in standings) w.Write((byte)s);
        });

        public static void ReadRoundEnd(byte[] d, out int roundIndex, out int[] standings)
        {
            using var r = Open(d);
            roundIndex = r.ReadByte();
            standings = new int[r.ReadByte()];
            for (int i = 0; i < standings.Length; i++) standings[i] = r.ReadByte();
        }

        public static byte[] Simple(MsgType t) => Build(t, _ => { });
        public static MsgType TypeOf(byte[] d) => d != null && d.Length > 0 ? (MsgType)d[0] : 0;

        static byte[] Build(MsgType t, Action<BinaryWriter> body)
        {
            using var ms = new MemoryStream(64);
            using var w = new BinaryWriter(ms);
            w.Write((byte)t);
            body(w);
            w.Flush();
            return ms.ToArray();
        }

        static BinaryReader Open(byte[] d)
        {
            var r = new BinaryReader(new MemoryStream(d, 1, d.Length - 1));
            return r;
        }
    }
}
