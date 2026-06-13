#pragma once

#if defined(_WIN32)
#define STAR_HILL_API extern "C" __declspec(dllexport)
#else
#define STAR_HILL_API extern "C"
#endif

STAR_HILL_API void SH_Reset();
STAR_HILL_API void SH_RecordChoice(int stance);
STAR_HILL_API int SH_GetScore(int stance);
STAR_HILL_API int SH_GetDominantStance();
