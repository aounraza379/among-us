using System;

namespace AmongUsChristmasTheme.Core.ThemeEngine;

/// <summary>
/// Snapshot of active Among Us ship sabotages polled safely at runtime with zero allocations.
/// </summary>
public readonly struct SabotageSnapshot
{
    public readonly bool Lights;
    public readonly bool Reactor;
    public readonly bool O2;
    public readonly bool Comms;

    public SabotageSnapshot(bool lights, bool reactor, bool o2, bool comms)
    {
        Lights = lights;
        Reactor = reactor;
        O2 = o2;
        Comms = comms;
    }

    public bool AnyEmergency => Reactor || O2;
    public bool AnyActive => Lights || Reactor || O2 || Comms;
}

/// <summary>
/// Lightweight, zero-allocation detector for live Among Us sabotages (Lights, Reactor, O2, Comms)
/// on The Skeld. Safely returns all-false in Menu, Lobby, or when systems are unavailable.
/// </summary>
public static class SabotageDetector
{
    public static SabotageSnapshot Poll()
    {
        ShipStatus? ship = ShipStatus.Instance;
        if (!ship || ship.Systems == null)
        {
            return default;
        }

        bool lights = false;
        bool reactor = false;
        bool o2 = false;
        bool comms = false;

        try
        {
            var systems = ship.Systems;

            if (systems.ContainsKey(SystemTypes.Electrical))
            {
                ISystemType? elec = systems[SystemTypes.Electrical];
                SwitchSystem? sw = elec?.TryCast<SwitchSystem>();
                if (sw != null && sw.ExpectedSwitches != sw.ActualSwitches)
                {
                    lights = true;
                }
            }

            if (systems.ContainsKey(SystemTypes.Reactor))
            {
                ISystemType? reactSys = systems[SystemTypes.Reactor];
                ReactorSystemType? react = reactSys?.TryCast<ReactorSystemType>();
                if (react != null && react.IsActive)
                {
                    reactor = true;
                }
            }

            if (systems.ContainsKey(SystemTypes.LifeSupp))
            {
                ISystemType? lifeSys = systems[SystemTypes.LifeSupp];
                LifeSuppSystemType? life = lifeSys?.TryCast<LifeSuppSystemType>();
                if (life != null && life.IsActive)
                {
                    o2 = true;
                }
            }

            if (systems.ContainsKey(SystemTypes.Comms))
            {
                ISystemType? commsSys = systems[SystemTypes.Comms];
                HudOverrideSystemType? hudOverride = commsSys?.TryCast<HudOverrideSystemType>();
                if (hudOverride != null && hudOverride.IsActive)
                {
                    comms = true;
                }
            }
        }
        catch
        {
            // Never disrupt gameplay if a map or custom mode uses non-standard system types.
        }

        return new SabotageSnapshot(lights, reactor, o2, comms);
    }
}
