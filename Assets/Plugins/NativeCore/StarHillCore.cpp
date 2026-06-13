#include "StarHillCore.h"

namespace
{
    constexpr int kStanceCount = 4;
    int g_scores[kStanceCount] = {0, 0, 0, 0};

    bool IsValidStance(int stance)
    {
        return stance >= 0 && stance < kStanceCount;
    }
}

void SH_Reset()
{
    for (int i = 0; i < kStanceCount; ++i)
    {
        g_scores[i] = 0;
    }
}

void SH_RecordChoice(int stance)
{
    if (IsValidStance(stance))
    {
        ++g_scores[stance];
    }
}

int SH_GetScore(int stance)
{
    if (!IsValidStance(stance))
    {
        return 0;
    }

    return g_scores[stance];
}

int SH_GetDominantStance()
{
    int best = 0;
    for (int i = 1; i < kStanceCount; ++i)
    {
        if (g_scores[i] > g_scores[best])
        {
            best = i;
        }
    }

    return best;
}
