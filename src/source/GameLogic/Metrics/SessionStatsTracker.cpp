#include "stdafx.h"
#include "GameLogic/Metrics/SessionStatsTracker.h"

#include <algorithm>
#include <chrono>
#include <deque>

namespace GameLogic::Metrics
{
namespace
{
using Clock = std::chrono::steady_clock;

constexpr double kCombatIdleTimeoutSec = 4.0;
constexpr double kDamageWindowSec = 30.0;
constexpr double kDamageMinWindowSec = 3.0;
constexpr double kFarmWindowSec = 90.0;
constexpr double kFarmMinWindowSec = 15.0;

struct TimedSample
{
    double t = 0.0;
    std::uint64_t value = 0;
};

struct State
{
    bool started = false;
    Clock::time_point startTime{};

    bool hasCombat = false;
    Clock::time_point lastHitTime{};
    double activeCombatSeconds = 0.0;

    std::uint64_t totalDamage = 0;
    std::uint32_t maxHit = 0;
    std::uint64_t totalExperience = 0;
    std::uint64_t totalZen = 0;
    std::uint32_t totalHits = 0;
    std::uint32_t criticalHits = 0;
    std::uint32_t excellentHits = 0;
    std::uint32_t missHits = 0;

    std::deque<TimedSample> damageSamples;
    std::deque<TimedSample> expSamples;
    std::deque<TimedSample> zenSamples;
};

State g_state;

double SessionSecondsNow()
{
    if (!g_state.started)
    {
        return 0.0;
    }
    return std::max(0.0, std::chrono::duration<double>(Clock::now() - g_state.startTime).count());
}

void EnsureStarted()
{
    if (!g_state.started)
    {
        g_state.started = true;
        g_state.startTime = Clock::now();
    }
}

void PruneAndSum(std::deque<TimedSample>& samples, double nowT, double windowSec, std::uint64_t& outSum)
{
    const double cutoff = nowT - windowSec;
    while (!samples.empty() && samples.front().t < cutoff)
    {
        samples.pop_front();
    }
    outSum = 0;
    for (const auto& s : samples)
    {
        outSum += s.value;
    }
}

double CurrentActiveCombatSeconds(Clock::time_point now)
{
    if (!g_state.hasCombat)
    {
        return 0.0;
    }
    const double sinceLast = std::max(0.0, std::chrono::duration<double>(now - g_state.lastHitTime).count());
    return g_state.activeCombatSeconds + std::min(sinceLast, kCombatIdleTimeoutSec);
}
} // namespace

void SessionStatsTracker::Reset()
{
    g_state = State{};
}

void SessionStatsTracker::RecordDamage(std::uint32_t damage, int damageType, bool isDouble, bool isCombo)
{
    EnsureStarted();
    const auto now = Clock::now();

    if (!g_state.hasCombat)
    {
        g_state.hasCombat = true;
        g_state.lastHitTime = now;
        g_state.activeCombatSeconds = 0.0;
    }
    else
    {
        const double delta = std::max(0.0, std::chrono::duration<double>(now - g_state.lastHitTime).count());
        if (delta <= kCombatIdleTimeoutSec)
        {
            g_state.activeCombatSeconds += delta;
        }
        g_state.lastHitTime = now;
    }

    if (damage == 0)
    {
        g_state.missHits += 1;
        return;
    }

    const std::uint32_t multiplier = isCombo ? 3u : (isDouble ? 2u : 1u);
    g_state.totalHits += multiplier;
    const std::uint64_t hitTotal = static_cast<std::uint64_t>(damage) * multiplier;
    g_state.totalDamage += hitTotal;
    if (damage > g_state.maxHit)
    {
        g_state.maxHit = damage;
    }

    if (damageType == 3) // DT_CRITICAL
    {
        g_state.criticalHits += multiplier;
    }
    else if (damageType == 2) // DT_EXCELLENT
    {
        g_state.excellentHits += multiplier;
    }

    g_state.damageSamples.push_back({g_state.activeCombatSeconds, hitTotal});
}

void SessionStatsTracker::RecordExperience(std::uint64_t exp)
{
    if (exp == 0)
    {
        return;
    }
    EnsureStarted();
    g_state.totalExperience += exp;
    g_state.expSamples.push_back({SessionSecondsNow(), exp});
}

void SessionStatsTracker::RecordZen(std::uint64_t zen)
{
    if (zen == 0)
    {
        return;
    }
    EnsureStarted();
    g_state.totalZen += zen;
    g_state.zenSamples.push_back({SessionSecondsNow(), zen});
}

SessionStatsSnapshot SessionStatsTracker::GetSnapshot()
{
    SessionStatsSnapshot snap;
    if (!g_state.started)
    {
        return snap;
    }

    const auto now = Clock::now();
    const double sessionElapsed = std::max(0.0, std::chrono::duration<double>(now - g_state.startTime).count());

    snap.elapsedSeconds = sessionElapsed;
    snap.totalDamage = g_state.totalDamage;
    snap.maxHit = g_state.maxHit;
    snap.totalExperience = g_state.totalExperience;
    snap.totalZen = g_state.totalZen;
    snap.totalHits = g_state.totalHits;
    snap.criticalHits = g_state.criticalHits;
    snap.excellentHits = g_state.excellentHits;
    snap.missHits = g_state.missHits;

    // Damage: active combat rolling window (30s, min 3s floor)
    if (g_state.hasCombat)
    {
        const double activeNow = CurrentActiveCombatSeconds(now);
        std::uint64_t windowDmg = 0;
        PruneAndSum(g_state.damageSamples, activeNow, kDamageWindowSec, windowDmg);
        const double dmgDenom = std::clamp(activeNow, kDamageMinWindowSec, kDamageWindowSec);
        snap.dps = static_cast<double>(windowDmg) / dmgDenom;
        snap.damagePerMin = snap.dps * 60.0;
    }

    // EXP & Zen: session rolling window (90s, min 15s floor)
    const double farmDenom = std::clamp(sessionElapsed, kFarmMinWindowSec, kFarmWindowSec);
    std::uint64_t windowExp = 0;
    PruneAndSum(g_state.expSamples, sessionElapsed, kFarmWindowSec, windowExp);
    snap.expPerMin = static_cast<double>(windowExp) / (farmDenom / 60.0);
    snap.expPerHour = static_cast<double>(windowExp) / (farmDenom / 3600.0);

    std::uint64_t windowZen = 0;
    PruneAndSum(g_state.zenSamples, sessionElapsed, kFarmWindowSec, windowZen);
    snap.zenPerMin = static_cast<double>(windowZen) / (farmDenom / 60.0);
    snap.zenPerHour = static_cast<double>(windowZen) / (farmDenom / 3600.0);

    return snap;
}
} // namespace GameLogic::Metrics
