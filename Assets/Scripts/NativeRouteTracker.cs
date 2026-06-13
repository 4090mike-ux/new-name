using System;
using System.Runtime.InteropServices;

public enum StoryStance
{
    Judgment = 0,
    Recovery = 1,
    Avoidance = 2,
    Facing = 3
}

public static class NativeRouteTracker
{
    private static readonly int[] FallbackScores = new int[4];

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private const string DllName = "StarHillCore";
    private static bool nativeAvailable = true;

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SH_Reset();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SH_RecordChoice(int stance);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SH_GetScore(int stance);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SH_GetDominantStance();
#endif

    public static void Reset()
    {
        Array.Clear(FallbackScores, 0, FallbackScores.Length);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        TryNative(delegate { SH_Reset(); });
#endif
    }

    public static void Record(StoryStance stance)
    {
        int index = (int)stance;
        if (index < 0 || index >= FallbackScores.Length)
        {
            return;
        }

        FallbackScores[index]++;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        TryNative(delegate { SH_RecordChoice(index); });
#endif
    }

    public static int GetScore(StoryStance stance)
    {
        int index = (int)stance;
        if (index < 0 || index >= FallbackScores.Length)
        {
            return 0;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (nativeAvailable)
        {
            try
            {
                return SH_GetScore(index);
            }
            catch (Exception ex) when (IsNativeLoadFailure(ex))
            {
                nativeAvailable = false;
            }
        }
#endif

        return FallbackScores[index];
    }

    public static StoryStance GetDominant()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (nativeAvailable)
        {
            try
            {
                int nativeStance = SH_GetDominantStance();
                if (nativeStance >= 0 && nativeStance < FallbackScores.Length)
                {
                    return (StoryStance)nativeStance;
                }
            }
            catch (Exception ex) when (IsNativeLoadFailure(ex))
            {
                nativeAvailable = false;
            }
        }
#endif

        int best = 0;
        for (int i = 1; i < FallbackScores.Length; i++)
        {
            if (FallbackScores[i] > FallbackScores[best])
            {
                best = i;
            }
        }

        return (StoryStance)best;
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private static void TryNative(Action nativeCall)
    {
        if (!nativeAvailable)
        {
            return;
        }

        try
        {
            nativeCall();
        }
        catch (Exception ex) when (IsNativeLoadFailure(ex))
        {
            nativeAvailable = false;
        }
    }

    private static bool IsNativeLoadFailure(Exception ex)
    {
        return ex is DllNotFoundException
            || ex is EntryPointNotFoundException
            || ex is BadImageFormatException;
    }
#endif
}
