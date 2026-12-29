using System;
using System.Collections.Generic;
using System.Linq;

// Allocated only for the current debug sample. No references to actors or items.
internal sealed class CombatMeter
{
    private readonly Dictionary<string,long> _skills=new();
    private readonly Dictionary<DamageType,long> _types=new();
    private readonly Dictionary<string,int> _casts=new();
    private long _damage, _bucket, _hits, _crits, _kills, _taken, _absorbed, _peak, _spent, _recovered;
    private double _seconds, _window, _afflicted;
    internal int Reactions, Applications, Triggered;
    internal int Experience, Gold, Iron, Items;

    internal void Tick(double delta,bool statuses)
    {
        _seconds+=delta;
        if (statuses) _afflicted+=delta;
        _window+=delta;
        if (_window<1) return;
        _peak=Math.Max(_peak,(long)(_bucket/_window));
        _bucket=0;
        _window=0;
    }

    internal void Strike(Damage payload,Hit hit)
    {
        _damage+=hit.Amount;
        _bucket+=hit.Amount;
        _hits++;
        if (hit.Killed) _kills++;
        if (hit.Critical) _crits++;
        string key=payload.Ability ?? (payload.Periodic ? "ailment" : payload.Contact!=null ? "weapon" : "passive");
        _skills[key]=_skills.GetValueOrDefault(key)+hit.Amount;
        _types[hit.Type]=_types.GetValueOrDefault(hit.Type)+hit.Amount;
    }

    internal void Cast(string id) => _casts[id]=_casts.GetValueOrDefault(id)+1;
    internal void Resource(int difference)
    {
        if (difference>0) _recovered+=difference;
        else _spent-=difference;
    }
    internal void Hurt(int amount,int absorbed)
    {
        _taken+=amount;
        _absorbed+=absorbed;
    }

    internal string PracticeReport()
    {
        double time=Math.Max(.01,_seconds);
        return $"{time:0.0}s     DPS {_damage/time:0}     Peak {_peak}     Hits {_hits}     Crit {_crits}\n   "+
            $"Primary/s +{_recovered/time:0.0} −{_spent/time:0.0}     Triggers {Triggered}     Reactions {Reactions}\n   "+
            $"Statuses {Applications}     Uptime {_afflicted/time:P0}\n   "+
            string.Join("\n   ",_skills.OrderByDescending(p=>p.Value).Select(p=>$"{p.Key}    {p.Value:N0}"));
    }

    internal string Report()
    {
        double time=Math.Max(.01,_seconds);
        return $"Sample {time:0.0}s   DPS {_damage/time:0}   Peak 1s {_peak}   Hits {_hits}   Crit {_crits}   Kills {_kills}\n"+
            $"HP lost {_taken-_absorbed}   Absorbed {_absorbed}   Primary/s +{_recovered/time:0.0} −{_spent/time:0.0}\n"+
            $"Per min   XP {Experience*60/time:0}   Items {Items*60/time:0.0}   Gold {Gold*60/time:0}   Iron {Iron*60/time:0}\n"+
            $"Triggers {Triggered}   Reactions {Reactions}   Status applies {Applications}   Any active {_afflicted/time:P0}\n"+
            string.Join("   ",_types.OrderByDescending(p=>p.Value).Take(4).Select(p=>$"{p.Key} {p.Value}"))+"\n"+
            string.Join("   ",_skills.OrderByDescending(p=>p.Value).Take(4).Select(p=>$"{p.Key} {p.Value}"))+"\n"+
            "Casts   "+string.Join("   ",_casts.OrderByDescending(p=>p.Value).Take(4).Select(p=>$"{p.Key} {p.Value/time:0.00}/s"));
    }
}
