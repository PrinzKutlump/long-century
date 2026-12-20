#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

/// <summary>The July Crisis outbreak and intervention decisions.</summary>
public static class GreatWar
{
    private static readonly Dictionary<string, string> NationTagsByName =
        ((List<object?>)((JsObject)Tables.Get("WORLD"))["nats"]!).Cast<JsObject>()
            .ToDictionary(row => Js.Str(row.Get("n")), row => Js.Str(row.Get("tag")), StringComparer.Ordinal);
    private static string NationTag(string name) => NationTagsByName[name];
    private const string OutbreakEvent = "july1914";
    private static readonly string Target = NationTag("Serbia");
    private static readonly string Mediator = NationTag("Russia");
    private const double ExitWear = 65;

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterEntryChoice() => Events.JulyCard = ChooseCard;

    internal static void RegisterOutbreakOverride(string initiator)
    {
        var dispatch = Events.Handlers[OutbreakEvent];
        Events.Handlers[OutbreakEvent] = new Events.EventHandler
        {
            Condition = dispatch.Condition,
            Who = dispatch.Who,
            Build = dispatch.Build,
            Run = state =>
            {
                var country = Helpers.C(state, initiator)!;
                var powers = List(state.G, "gp").Select(Js.Str).ToHashSet();
                var involved = state.Nations.Select(entry => entry.Value).OfType<JsObject>().Where(nation =>
                    powers.Contains(Js.Str(nation.Get("tag")))).ToArray();
                if (Js.Or0(Field(country, "rel", Target)) < -25 &&
                    involved.Any(nation => Ties(state, nation, [initiator], [Target]) >= 4) &&
                    involved.Any(nation => Ties(state, nation, [Target], [initiator]) >= 4))
                    StartOutbreak(state, country);
                else
                {
                    History.HistoricalRelations(Target, 20)(state, country);
                    History.HistoricalRelations(Mediator, 20)(state, country);
                    Money.Msg(state, "diplomacy", $"{country.Get("n")} seeks mediation with {Helpers.C(state, Target)!.Get("n")}.");
                }
                return null;
            },
        };
    }

    internal static void StartOutbreak(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var goal = new JsObject { ["k"] = "humble", ["tag"] = Target, ["hist"] = 1.0, ["managed"] = true };
        var war = Diplomacy.DeclareWar(state, tag, Target, goal);
        if (war is null)
        {
            Money.Msg(state, "diplomacy", "The ultimatum expires without a declaration of war.");
            return;
        }
        war["july"] = new JsObject
        {
            ["wear"] = new JsObject { [tag] = 0.0, [Target] = 0.0 },
            ["answers"] = new JsObject(), ["general"] = false,
        };
        Money.Msg(state, "diplomacy", "The July Crisis becomes a regional war. Treaty partners must decide whether to intervene.");
    }

    public static void EntryMonth(State state)
    {
        foreach (var war in List(state.G, "wars").OfType<JsObject>())
        {
            if (war.Get("july") is not JsObject july) continue;
            var age = state.T - Js.Num(war.Get("start"));
            if (age > 0 && age <= 18)
            {
                var answers = (JsObject)july["answers"]!;
                foreach (var country in state.Nations.Select(entry => entry.Value).OfType<JsObject>())
                {
                    var tag = Js.Str(country.Get("tag"));
                    if (Js.Truthy(answers.Get(tag)) || Alignment(state, country, war) is not { } alignment) continue;
                    if (tag == state.Player && !Js.Truthy(country.Get("ai")))
                        OpenEntry(state, war, alignment.Side);
                    else if (alignment.Weight >= 4)
                        Join(state, war, july, country, alignment.Side);
                }
            }
            if (!Js.Truthy(july.Get("general"))) Escalate(state, war, july);
        }
        ExitMonth(state);
        JulyConferences(state);
    }

    private static void Escalate(State state, JsObject war, JsObject july)
    {
        var powers = List(state.G, "gp").Select(Js.Str).ToHashSet();
        var attackers = List(war, "att").Select(Js.Str).ToList();
        var defenders = List(war, "def").Select(Js.Str).ToList();
        if (attackers.Count(powers.Contains) + defenders.Count(powers.Contains) < 3 ||
            !attackers.Any(powers.Contains) || !defenders.Any(powers.Contains)) return;
        july["general"] = true;
        Money.Msg(state, "war", "The regional conflict has escalated into a Great War.");
    }

    /// <summary>julyWear(w,c): war exhaustion from occupied land, the deficit and war spending, plus the same rise in we.</summary>
    public static double JulyWear(State state, JsObject war, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var land = Helpers.ProvsOf(state, tag);
        var stat = (JsObject)country["stat"]!;
        var inc = System.Math.Max(1, Js.Or0(stat.Get("inc")));
        var occupied = land.Count(p => Js.Truthy(p.Get("ctl")) && !Js.StrictEquals(p.Get("ctl"), tag)) /
            (double)System.Math.Max(1, land.Count);
        var deficit = Helpers.Clamp(-Js.Or0(stat.Get("net")) / inc, 0, 1);
        var spending = Helpers.Clamp(Js.Or0(stat.Get("gov")) / inc, 0, 1);
        var inWear = (JsObject)((JsObject)war["july"]!)["wear"]!;
        var previous = Js.Or0(inWear.Get(tag));
        var next = Helpers.Clamp(previous + .45 + 1.4 * occupied + .55 * deficit + .25 * spending, 0, 100);
        inWear[tag] = next;
        country["we"] = Helpers.Clamp(Js.Or0(country.Get("we")) + System.Math.Max(0, next - previous), 0, 100);
        return next;
    }

    /// <summary>julySeparate(w,c): a non-leader leaves the war, four-year truces, occupied land returned, 5 prestige lost.</summary>
    public static bool Separate(State state, JsObject war, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var attackers = List(war, "att");
        var own = attackers.Contains(tag) ? attackers : List(war, "def");
        var foes = ReferenceEquals(own, attackers) ? List(war, "def") : attackers;
        var index = own.IndexOf(tag);
        if (index < 1) return false;
        own.RemoveAt(index);
        country["war"] = List(country, "war").Where(id => !Js.StrictEquals(id, war.Get("id"))).ToList();
        foreach (var foe in foes.Cast<string>())
        {
            if (Helpers.C(state, foe) is not { } other) continue;
            var truce = Object(country, "truce");
            truce[foe] = System.Math.Max(Js.Or0(truce.Get(foe)), state.T + 48);
            var back = Object(other, "truce");
            back[tag] = System.Math.Max(Js.Or0(back.Get(tag)), state.T + 48);
        }
        foreach (var province in state.PList)
        {
            var owner = province.Get("o");
            var controller = province.Get("ctl");
            if (Js.StrictEquals(controller, owner)) continue;
            var ours = Js.StrictEquals(owner, tag) && foes.Contains(controller);
            var theirs = Js.StrictEquals(controller, tag) && foes.Contains(owner);
            if ((!ours && !theirs) || Helpers.C(state, Js.Str(owner)) is not { } ownerCountry ||
                Helpers.C(state, Js.Str(controller)) is not { } controllerCountry ||
                Investment.AtWarWith(ownerCountry, controllerCountry)) continue;
            province["ctl"] = owner;
        }
        ((JsObject)((JsObject)war["july"]!)["answers"]!)[tag] = "withdrawn";
        country["pres"] = System.Math.Max(0, Js.Num(country.Get("pres")) - 5);
        Money.Msg(state, "diplomacy", $"{country.Get("n")} signs a separate peace and leaves the war.");
        return true;
    }

    /// <summary>julyArmistice(w,c): a war leader proposes peace; war score and enemy wear decide between victory and white peace.</summary>
    public static bool Armistice(State state, JsObject war, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var attackers = List(war, "att");
        var own = attackers.Contains(tag) ? attackers : List(war, "def");
        var foes = ReferenceEquals(own, attackers) ? List(war, "def") : attackers;
        if (!Js.StrictEquals(own.FirstOrDefault(), tag)) return false;
        var signed = Js.Num(war.Get("ws"));
        if (!ReferenceEquals(own, attackers)) signed = -signed;
        var enemyWear = Js.Or0(((JsObject)((JsObject)war["july"]!)["wear"]!).Get(Js.Str(foes.FirstOrDefault())));
        if (enemyWear < 45 && System.Math.Abs(signed) > 15 && signed < 35) return false;
        var winner = signed >= 35 ? (ReferenceEquals(own, attackers) ? "att" : "def") : "white";
        if (Js.Truthy(((JsObject)war["july"]!).Get("general")))
        {
            var chair = Js.Str((winner == "def" ? List(war, "def") : List(war, "att"))[0]);
            var other = Js.Str((winner == "def" ? List(war, "att") : List(war, "def"))[0]);
            Conferences(state).Add(new JsObject
            {
                ["war"] = war.Get("id"), ["t"] = (double)state.T, ["chair"] = chair, ["other"] = other,
                ["victory"] = winner is "att" or "def", ["score"] = war.Get("ws"),
            });
        }
        Diplomacy.EndWar(state, war, winner);
        return true;
    }

    /// <summary>julyMonth's exit pass: one wear threshold for every seat, the human's card and the AI's choice.</summary>
    public static void ExitMonth(State state)
    {
        foreach (var war in List(state.G, "wars").OfType<JsObject>().ToArray())
        {
            if (war.Get("july") is not JsObject july) continue;
            var participants = List(war, "att").Concat(List(war, "def")).Select(Js.Str).ToArray();
            var review = july["review"] as JsObject;
            foreach (var tag in participants)
            {
                if (Helpers.C(state, tag) is not { } country) continue;
                var wear = JulyWear(state, war, country);
                if (wear < ExitWear || state.T < Js.Or0(review?.Get(tag))) continue;
                if (tag == state.Player && !Js.Truthy(country.Get("ai")))
                {
                    if (!Js.Truthy(state.G.Get("card"))) OpenExit(state, war, country);
                }
                else if (Lead(war, tag))
                {
                    if (Armistice(state, war, country)) break;
                }
                else Separate(state, war, country);
            }
        }
    }

    /// <summary>G.peaceConferences, created on the first general-war peace as in the JS endWar wrapper.</summary>
    private static List<object?> Conferences(State state)
    {
        if (state.G.Get("peaceConferences") is List<object?> list) return list;
        list = new List<object?>();
        state.G["peaceConferences"] = list;
        return list;
    }

    public static void JulyConferences(State state)
    {
        if (state.G.Get("peaceConferences") is not List<object?> conferences) return;
        foreach (var entry in conferences.OfType<JsObject>().ToList())
        {
            if (Js.Truthy(entry.Get("resolved")) || state.T <= Js.Num(entry.Get("t"))) continue;
            var chair = Helpers.C(state, Js.Str(entry.Get("chair")));
            var other = Helpers.C(state, Js.Str(entry.Get("other")));
            if (chair is null || other is null || !Js.Truthy(chair.Get("alive")) ||
                !Js.Truthy(other.Get("alive"))) { entry["resolved"] = "lapsed"; continue; }
            if (Js.StrictEquals(entry.Get("chair"), state.Player) && !Js.Truthy(chair.Get("ai")))
            {
                if (Js.Truthy(state.G.Get("card"))) continue;
                JsObject Opt(string k, string label, string txt) =>
                    new() { ["k"] = k, ["label"] = label, ["txt"] = txt };
                var options = new List<object?>
                {
                    Opt("reconcile", "Seek reconciliation",
                        "Improve relations by 20 and extend the minimum truce to six years."),
                };
                if (Js.Num(chair.Get("tr")) > 0)
                    options.Add(Opt("rebuild", "Offer reconstruction aid",
                        "Offer up to half a month’s revenue. If accepted, relations improve by 25 " +
                        "and the truce lasts at least six years."));
                if (Js.Truthy(entry.Get("victory")))
                    options.Add(Opt("reparations", "Demand reparations",
                        "Receive up to 4% of the other government's monthly income for three years. " +
                        "Relations worsen by 15."));
                Events.CardOpen(state, new JsObject
                {
                    ["kind"] = "july", ["id"] = "july-conference",
                    ["ctx"] = new JsObject { ["war"] = entry.Get("war") },
                    ["title"] = "The peace conference",
                    ["txt"] = "The fighting is over. You now set the supplementary terms with " +
                        Js.Str(other.Get("n")) + ".",
                    ["def"] = "reconcile", ["opts"] = options,
                });
                continue;
            }
            ResolveConference(state, entry,
                Js.Truthy(entry.Get("victory")) && System.Math.Abs(Js.Num(entry.Get("score"))) >= 50
                    ? "reparations" : "reconcile");
        }
    }

    private static void ResolveConference(State state, JsObject conference, string key)
    {
        var win = Helpers.C(state, Js.Str(conference.Get("chair")));
        var lose = Helpers.C(state, Js.Str(conference.Get("other")));
        if (Js.Truthy(conference.Get("resolved")) || win is null || lose is null ||
            !Js.Truthy(win.Get("alive")) || !Js.Truthy(lose.Get("alive"))) return;
        conference["resolved"] = key;
        var winTag = Js.Str(win.Get("tag"));
        var loseTag = Js.Str(lose.Get("tag"));
        if (key == "rebuild")
        {
            var inc = Js.Or0((win.Get("stat") as JsObject)?.Get("inc"));
            if (inc == 0) inc = 1000;
            var amount = System.Math.Min(System.Math.Max(0, Js.Num(win.Get("tr"))), inc * .5);
            if (amount <= 0 || Js.Or0(((JsObject)lose["rel"]!).Get(winTag)) < -75)
            {
                conference["resolved"] = "rebuild-refused";
                Money.Msg(state, "diplomacy", "The reconstruction proposal was refused. Existing peace terms stand.");
                return;
            }
            win["tr"] = Js.Num(win.Get("tr")) - amount;
            lose["tr"] = Js.Num(lose.Get("tr")) + amount;
            History.HistoricalRelations(loseTag, 25)(state, win);
            Truce(win, loseTag, state.T);
            Truce(lose, winTag, state.T);
            Money.Msg(state, "diplomacy", "The conference agrees on " + Pounds(amount) +
                " in reconstruction aid and a six-year truce.");
            return;
        }
        var reparations = key == "reparations" && Js.Truthy(conference.Get("victory"));
        if (reparations)
        {
            var owes = lose["owes"] as List<object?> ?? new List<object?>();
            lose["owes"] = owes;
            owes.Add(new JsObject { ["to"] = win.Get("tag"), ["share"] = .04, ["until"] = (double)state.T + 36 });
            History.HistoricalRelations(loseTag, -15)(state, win);
        }
        else
        {
            History.HistoricalRelations(loseTag, 20)(state, win);
            Truce(win, loseTag, state.T);
            Truce(lose, winTag, state.T);
        }
        Money.Msg(state, "diplomacy", "The peace conference adopts " +
            (reparations ? "three years of reparations." : "a reconciliation agreement."));
    }
    private static void Truce(JsObject country, string other, int month)
    {
        var truce = Object(country, "truce");
        truce[other] = System.Math.Max(Js.Or0(truce.Get(other)), month + 72);
    }

    private static string Pounds(double value)
    {
        var a = System.Math.Abs(value);
        var s = value < 0 ? "£−" : "£";
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        return a >= 1e6 ? s + (a / 1e6).ToString(a >= 1e7 ? "0" : "0.0", culture) + "M"
            : a >= 1e4 ? s + Js.Str(Helpers.Round(a / 1e3)) + "k"
            : a >= 1e3 ? s + (a / 1e3).ToString("0.0", culture) + "k"
            : s + Js.Str(Helpers.Round(a));
    }

    private static int Ties(State state, JsObject country, IReadOnlyList<object?> side, IReadOnlyList<object?> enemy)
    {
        var tag = Js.Str(country.Get("tag"));
        if (!Js.Truthy(country.Get("alive")) || side.Contains(tag) || enemy.Contains(tag) ||
            List(country, "war").Count != 0) return 0;
        if (enemy.Cast<string>().Any(other => Js.Or0(Field(country, "truce", other)) > state.T) ||
            side.Cast<string>().Any(other => Helpers.C(state, other) is { } partner &&
                Investment.AtWarWith(country, partner))) return 0;

        var weight = 0;
        foreach (var other in side.Cast<string>())
        {
            if (Helpers.C(state, other) is not { } partner || !Js.Truthy(partner.Get("alive"))) continue;
            if (List(country, "ally").Contains(other) || List(partner, "ally").Contains(tag))
                weight = System.Math.Max(weight, 4);
            if (List(country, "guar").Contains(other)) weight = System.Math.Max(weight, 5);
            if (Js.StrictEquals(country.Get("sphere"), other) || Js.StrictEquals(partner.Get("sphere"), tag) ||
                Js.StrictEquals(country.Get("overlord"), other)) weight = System.Math.Max(weight, 3);
        }
        return weight > 0 && enemy.Cast<string>().Any(other => Js.Or0(Field(country, "rel", other)) < -35)
            ? weight + 1 : weight;
    }

    private static (int Side, int Weight)? Alignment(State state, JsObject country, JsObject war)
    {
        var attackers = List(war, "att");
        var defenders = List(war, "def");
        var attack = Ties(state, country, attackers, defenders);
        var defence = Ties(state, country, defenders, attackers);
        return attack == defence ? null : (attack > defence ? 1 : 2, System.Math.Max(attack, defence));
    }

    private static void Join(State state, JsObject war, JsObject july, JsObject country, int side)
    {
        var tag = Js.Str(country.Get("tag"));
        var answers = (JsObject)july["answers"]!;
        if (Alignment(state, country, war)?.Side != side || Js.Truthy(answers.Get(tag))) return;
        Diplomacy.JoinWar(state, war, tag, side);
        answers[tag] = "joined";
        ((JsObject)july["wear"]!)[tag] = 0.0;
        Money.Msg(state, "war", $"{country.Get("n")} enters the July Crisis war alongside {Leader(state, war, side)}.");
    }

    private static void OpenEntry(State state, JsObject war, int side)
    {
        var leader = Leader(state, war, side);
        Events.CardOpen(state, new JsObject
        {
            ["kind"] = "july", ["id"] = "july-entry", ["ctx"] = new JsObject { ["war"] = war.Get("id"), ["side"] = (double)side },
            ["title"] = "The call to intervene",
            ["txt"] = leader + " is asking for support. Your current treaties make intervention possible.",
            ["history"] = "In 1914 several powers entered the war following a series of separate decisions. Some remained neutral.",
            ["def"] = "neutral", ["opts"] = new List<object?>
            {
                new JsObject { ["k"] = "join", ["label"] = "Join " + leader, ["txt"] = "Enter the war on that side." },
                new JsObject { ["k"] = "neutral", ["label"] = "Remain neutral", ["txt"] = "Decline entry in this escalation." },
            },
        });
    }

    private static void ChooseCard(State state, JsObject card, string key)
    {
        if (state.Player is not { } tag || !Events.Alive(state, tag)) return;
        var context = (JsObject)card["ctx"]!;
        if (Js.StrictEquals(card.Get("id"), "july-conference"))
        {
            var conference = (state.G.Get("peaceConferences") as List<object?>)?.OfType<JsObject>()
                .FirstOrDefault(p => Js.StrictEquals(p.Get("war"), context.Get("war")));
            if (conference is not null && !Js.Truthy(conference.Get("resolved")))
                ResolveConference(state, conference, key);
            return;
        }
        var war = List(state.G, "wars").OfType<JsObject>().FirstOrDefault(w =>
            Js.StrictEquals(w.Get("id"), context.Get("war")));
        if (war?.Get("july") is not JsObject july) return;
        var country = Helpers.C(state, tag)!;
        if (key == "join") Join(state, war, july, country, (int)Js.Num(context.Get("side")));
        if (key == "neutral") ((JsObject)july["answers"]!)[tag] = "neutral";
        if (key == "continue")
        {
            if (july["review"] is not JsObject review)
            {
                review = new JsObject();
                july["review"] = review;
            }
            review[tag] = (double)state.T + 12;
        }
        if (key == "exit") Separate(state, war, country);
        if (key == "armistice" && !Armistice(state, war, country))
            Money.Msg(state, "diplomacy", "The opposing government declines the armistice.");
    }

    private static void OpenExit(State state, JsObject war, JsObject country)
    {
        var lead = Lead(war, Js.Str(country.Get("tag")));
        var wear = Js.Str(Helpers.Round(Js.Num(((JsObject)((JsObject)war["july"]!)["wear"]!)
            .Get(Js.Str(country.Get("tag"))))));
        var choice = lead ? "armistice" : "exit";
        var label = lead ? "Propose an armistice" : "Sign a separate peace";
        var hint = lead
            ? "If your opponent agrees, end the war. The war score and enemy exhaustion affect acceptance."
            : "Return occupied provinces, leave the war, sign a four-year truce and lose 5 prestige.";
        Events.CardOpen(state, new JsObject
        {
            ["kind"] = "july", ["id"] = "july-exit", ["ctx"] = new JsObject { ["war"] = war.Get("id") },
            ["title"] = "A government under strain",
            ["txt"] = "War exhaustion has reached " + wear + " out of 100. Unless you choose otherwise, " +
                "your government does what any other would at this point.",
            ["def"] = choice, ["opts"] = new List<object?>
            {
                new JsObject { ["k"] = choice, ["label"] = label, ["txt"] = hint },
                new JsObject
                {
                    ["k"] = "continue", ["label"] = "Continue the war",
                    ["txt"] = "Keep fighting. A new peace review can follow in twelve months.",
                },
            },
        });
    }

    private static bool Lead(JsObject war, string tag) =>
        Js.StrictEquals(List(war, "att").FirstOrDefault(), tag) ||
        Js.StrictEquals(List(war, "def").FirstOrDefault(), tag);

    private static string Leader(State state, JsObject war, int side) =>
        Js.Str(Helpers.C(state, Js.Str(List(war, side == 1 ? "att" : "def")[0]))!.Get("n"));

    private static List<object?> List(JsObject row, string field) => row.Get(field) as List<object?> ?? [];
    private static object? Field(JsObject row, string field, string key) => (row.Get(field) as JsObject)?.Get(key);
    private static JsObject Object(JsObject row, string field) => (JsObject)row[field]!;
}
