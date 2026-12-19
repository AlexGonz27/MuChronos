#pragma once

#include <cstdint>

namespace GameLogic::Metrics
{
struct SessionStatsSnapshot
{
    double elapsedSeconds = 0.0;

    std::uint64_t totalDamage = 0;
    std::uint32_t maxHit = 0;
    double damagePerMin = 0.0;
    double dps = 0.0;

    std::uint64_t totalExperience = 0;
    double expPerMin = 0.0;
    double expPerHour = 0.0;

    std::uint64_t totalZen = 0;
    double zenPerMin = 0.0;
    double zenPerHour = 0.0;

    std::uint32_t totalHits = 0;
    std::uint32_t criticalHits = 0;
    std::uint32_t excellentHits = 0;
    std::uint32_t missHits = 0;
};

class SessionStatsTracker
{
public:
    static void Reset();
    static void RecordDamage(std::uint32_t damage, int damageType, bool isDouble, bool isCombo);
    static void RecordExperience(std::uint64_t exp);
    static void RecordZen(std::uint64_t zen);
    static SessionStatsSnapshot GetSnapshot();
};
} // namespace GameLogic::Metrics
