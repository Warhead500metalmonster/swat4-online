// steam_api64.dll cagrilari.
using System;
using System.Runtime.InteropServices;
using System.Text;

static class Api
{
    const string D = "steam_api64";
    const CallingConvention C = CallingConvention.Cdecl;
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr LoadLibraryW(string y);
    [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_InitFlat(byte[] hata);
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_Shutdown();
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_GetHSteamPipe();
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_ManualDispatch_Init();
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_ManualDispatch_RunFrame(int p);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ManualDispatch_GetNextCallback(int p, out Mesaj m);
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_ManualDispatch_FreeLastCallback(int p);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ManualDispatch_GetAPICallResult(int p, ulong c, byte[] b, int n, int tur, [MarshalAs(UnmanagedType.I1)] out bool hata);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamFriends_v018();
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamMatchmaking_v009();
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamNetworkingSockets_SteamAPI_v013();
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamNetworkingUtils_SteamAPI_v004();
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_SteamUser_v023();
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_ISteamNetworkingUtils_InitRelayNetworkAccess(IntPtr s);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamUser_GetSteamID(IntPtr s);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_ISteamFriends_GetPersonaName(IntPtr s);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamFriends_GetFriendCount(IntPtr s, int f);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamFriends_GetFriendByIndex(IntPtr s, int i, int f);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamFriends_GetFriendPersonaState(IntPtr s, ulong u);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_ISteamFriends_GetFriendPersonaName(IntPtr s, ulong u);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamFriends_GetFriendGamePlayed(IntPtr s, ulong u, out OyunBilgi b);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_CreateLobby(IntPtr s, int tur, int en);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_JoinLobby(IntPtr s, ulong l);
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_ISteamMatchmaking_LeaveLobby(IntPtr s, ulong l);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamMatchmaking_InviteUserToLobby(IntPtr s, ulong l, ulong u);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamMatchmaking_GetNumLobbyMembers(IntPtr s, ulong l);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_GetLobbyMemberByIndex(IntPtr s, ulong l, int i);
    [DllImport(D, CallingConvention = C)] public static extern ulong SteamAPI_ISteamMatchmaking_GetLobbyOwner(IntPtr s, ulong l);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr SteamAPI_ISteamMatchmaking_GetLobbyData(IntPtr s, ulong l, byte[] k);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamMatchmaking_SetLobbyData(IntPtr s, ulong l, byte[] k, byte[] v);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamMatchmaking_RequestLobbyData(IntPtr s, ulong l);
    [DllImport(D, CallingConvention = C)] public static extern uint SteamAPI_ISteamNetworkingSockets_CreateListenSocketP2P(IntPtr s, int port, int n, IntPtr ayar);
    [DllImport(D, CallingConvention = C)] public static extern uint SteamAPI_ISteamNetworkingSockets_ConnectP2P(IntPtr s, byte[] kim, int port, int n, IntPtr ayar);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingSockets_AcceptConnection(IntPtr s, uint b);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamNetworkingSockets_CloseConnection(IntPtr s, uint b, int neden, byte[] not, [MarshalAs(UnmanagedType.I1)] bool bekle);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamNetworkingSockets_CloseListenSocket(IntPtr s, uint d);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingSockets_SendMessageToConnection(IntPtr s, uint b, byte[] v, uint n, int bayrak, out long no);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingSockets_ReceiveMessagesOnConnection(IntPtr s, uint b, [Out] IntPtr[] m, int en);
    [DllImport(D, CallingConvention = C)] public static extern void SteamAPI_SteamNetworkingMessage_t_Release(IntPtr m);
    [DllImport(D, CallingConvention = C)] public static extern int SteamAPI_ISteamNetworkingSockets_GetConnectionRealTimeStatus(IntPtr s, uint b, byte[] durum, int n, IntPtr serit);
    [DllImport(D, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SteamAPI_ISteamNetworkingUtils_SetGlobalConfigValueInt32(IntPtr s, int ayar, int deger);

    [StructLayout(LayoutKind.Sequential)] public struct Mesaj { public int kullanici, tur; public IntPtr veri; public int boy; }
    [StructLayout(LayoutKind.Sequential)] public struct OyunBilgi { public ulong oyun; public uint ip; public ushort port, sorgu; public ulong lobi; }

    public static string Metin(IntPtr p)
    {
        if (p == IntPtr.Zero) return "";
        int n = 0; while (Marshal.ReadByte(p, n) != 0) n++;
        var b = new byte[n]; Marshal.Copy(p, b, 0, n); return Encoding.UTF8.GetString(b);
    }
    public static byte[] Z(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }
    public static byte[] Kimlik(ulong id)   // SteamNetworkingIdentity: tur=16 (SteamID), boy=8
    {
        var b = new byte[136]; b[0] = 16; b[4] = 8;
        BitConverter.GetBytes(id).CopyTo(b, 8); return b;
    }
}
