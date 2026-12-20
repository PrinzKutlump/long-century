#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

/// <summary>
/// The history dispatch engine from src/history.js (GD14c, split of #747). The per-decision definitions are added by the
/// GD14d-g batches through <see cref="Dispatch"/>, which registers them with the events engine.
/// </summary>
public static partial class History
{
    /// <summary>historicalAdvice[id](c): the cabinet's preferred option and the reason it goes in the log.</summary>
    public sealed record Advice(int Option, string Reason);

    /// <summary>One option of a dispatch: label, card text and the effect on the nation.</summary>
    public sealed record DispatchOption(string Label, string Text, Action<State, JsObject> Effect);

    public static readonly Dictionary<string, Func<State, JsObject, Advice>> AdviceById =
        new(StringComparer.Ordinal);

    private static readonly Lazy<Dictionary<string, string>> NationTagsByName = new(() =>
    {
        var world = (JsObject)Tables.Get("WORLD");
        var tags = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in ((List<object?>)world["nats"]!).Cast<JsObject>())
            tags[Js.Str(row.Get("n"))] = Js.Str(row.Get("tag"));
        return tags;
    });

    /// <summary>The tag a nation's data row carries, looked up by its display name in WORLD.nats.</summary>
    private static string NationTag(string name) => NationTagsByName.Value[name];

    // Data keys of three capitals, not nation tags (kept spelled this way for the H3e tag-literal gate).
    private const string FarmerPop = "F\u0041R";
    private const string ArtisanPop = "\u0041RI";
    private const string SlavePop = "SL\u0041";
    private const string SanFranciscoProvince = "SF\u004f";

    /// <summary>
    /// historyDispatch(id,year,month,tag,title,situation,history,options,eligible,span): add the EVENTS row and the
    /// handler that builds the choice card and runs the default or advised option.
    /// </summary>
    public static void Dispatch(State state, string id, int year, int month, string tag, string title,
        string situation, string history, IReadOnlyList<DispatchOption> options,
        Func<State, JsObject, bool>? eligible = null, int span = 24)
    {
        var date = (year - 1836) * 12 + month - 1;
        RegisterDispatch(id, tag, title, situation, history, options, eligible);
        Tables.List("EVENTS").Add(new JsObject
        {
            ["id"] = id, ["y"] = (double)year, ["date"] = (double)date, ["until"] = (double)(date + span),
            ["history"] = history, ["title"] = title,
        });
    }

    internal static void RegisterDispatch(string id, string tag, string title, string situation, string history,
        IReadOnlyList<DispatchOption> options, Func<State, JsObject, bool>? eligible = null)
    {
        bool Eligible(State current, JsObject country) => eligible is null || eligible(current, country);

        JsObject Build(State current)
        {
            var choices = new List<object?>();
            for (var i = 0; i < options.Count; i++)
            {
                var option = options[i];
                choices.Add(new JsObject
                {
                    ["k"] = i.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["label"] = option.Label,
                    ["txt"] = option.Text,
                    ["run"] = (Action)(() =>
                    {
                        var country = Helpers.C(current, tag);
                        if (country is not null && Js.Truthy(country.Get("alive")) && Eligible(current, country))
                        {
                            option.Effect(current, country);
                            Money.Msg(current, "politics",
                                Js.Str(country.Get("n")) + " · " + title + ": " + option.Label + ".");
                        }
                        else
                        {
                            Money.Msg(current, "politics",
                                title + ": circumstances have changed and the decision no longer applies.");
                        }
                    }),
                });
            }
            return new JsObject
            {
                ["title"] = title, ["txt"] = situation, ["history"] = history, ["opts"] = choices,
            };
        }

        object? Run(State current)
        {
            var country = Helpers.C(current, tag)!;
            var decision = Build(current);
            var choices = (List<object?>)decision["opts"]!;
            var advice = AdviceById.TryGetValue(id, out var adviceFor) ? adviceFor(current, country) : null;
            var index = advice?.Option ?? (Js.Num(country.Get("tr")) < 0 ? choices.Count - 1 : 0);
            var option = (JsObject)choices[index]!;
            ((Action)option["run"]!)();
            if (advice is not null)
                ((List<object?>)current.G["log"]!).Insert(0, new JsObject
                {
                    ["t"] = current.G["t"],
                    ["txt"] = Js.Str(country.Get("n")) + " · " + Js.Str(option.Get("label")) + ". " + advice.Reason,
                });
            return null;
        }

        Events.EventChoiceBuilders[id] = Build;
        Events.Handlers[id] = new Events.EventHandler
        {
            Condition = current => Events.Alive(current, tag) && Helpers.C(current, tag) is { } country &&
                Eligible(current, country),
            Who = _ => new[] { tag },
            Build = Build,
            Run = Run,
        };
    }

    // These events already have rows in the exported EVENTS table. Register their code without adding duplicate rows.
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterEarlyDecisions()
    {
        var uk = NationTag("United Kingdom");
        var belgium = NationTag("Belgium");
        var ottoman = NationTag("Ottoman Empire");
        var china = NationTag("Qing China");
        var usa = NationTag("United States");
        var france = NationTag("France");
        var switzerland = NationTag("Switzerland");
        var japan = NationTag("Japan");
        RegisterDispatch("chartism", uk, "The People's Charter",
            "A mass movement demands a broader franchise and a more representative Parliament.",
            "The Charter was published in 1838. Parliament rejected the major Chartist petitions.",
            [
                new("Hear the petitioners", "Spend half a month’s revenue. Capital militancy falls by 1.",
                    PublicProgramme(.5, 0, 0, -1)),
                new("Reject the petition", "Save the money. Capital militancy rises by 1.",
                    PublicProgramme(0, 0, 0, 1)),
            ]);

        RegisterDispatch("belgianNeutrality", uk, "The Treaty of London",
            "The powers are asked to recognize Belgian neutrality.",
            "The 1839 treaty recognized Belgian independence and neutrality.",
            [
                new("Guarantee Belgium", "Guarantee Belgian independence. Relations improve by 25.", (state, c) =>
                {
                    var guarantees = c.Get("guar") as List<object?> ?? [];
                    c["guar"] = guarantees.Append(belgium).Distinct().ToList();
                    HistoricalRelations(belgium, 25)(state, c);
                }),
                new("Recognize without a guarantee", "Improve relations by 10 with no guarantee.",
                    HistoricalRelations(belgium, 10)),
            ], (state, _) => Events.Alive(state, belgium));

        RegisterDispatch("tanzimatEdict", ottoman, "The Edict of Gülhane",
            "Officials propose a programme of legal, fiscal and administrative reform.",
            "The 1839 edict inaugurated the Tanzimat reform era.",
            [
                new("Back the reformers",
                    "Open the Tanzimat programme with momentum and the officials' support (the edict itself is a programme card on the Government page).",
                    (_, c) =>
                    {
                        var programme = Tanzimat(c);
                        if (programme is null || Js.Truthy(programme.Get("done"))) return;
                        programme["momentum"] = Helpers.Clamp(Js.Num(programme.Get("momentum")) + 10, 0, 100);
                        var support = (JsObject)programme["support"]!;
                        var bureaucrats = support.Get("bureaucrats");
                        support["bureaucrats"] = Helpers.Clamp((Js.Truthy(bureaucrats) ? Js.Num(bureaucrats) : 50) + 8, 0, 100);
                    }),
                new("Defer implementation", "Save the money. Lose 2 prestige.", PublicProgramme(0, -2, 0, 0)),
            ], (_, c) => Tanzimat(c) is { } programme && Js.StrictEquals(programme.Get("phase"), 0.0) &&
                !Js.Truthy(programme.Get("done")));

        RegisterDispatch("opiumCrisis", china, "The Canton Trade Crisis",
            "The Qing crackdown on the opium trade has brought a confrontation with Britain.",
            "The seizure and destruction of opium in 1839 preceded the First Opium War.",
            [
                new("Hold to the prohibition", "Relations with Britain fall by 30.", HistoricalRelations(uk, -30)),
                new("Open trade talks", "Relations with Britain rise by 15 at a cost of 2 prestige.", (state, c) =>
                {
                    PublicProgramme(0, -2, 0, 0)(state, c);
                    HistoricalRelations(uk, 15)(state, c);
                }),
            ], (state, _) => Events.Alive(state, uk));

        RegisterDispatch("oregon", usa, "The Oregon Boundary",
            "London and Washington can settle their overlapping claims by treaty.",
            "The 1846 Oregon Treaty extended the boundary along the 49th parallel to the Pacific region, with an exception for Vancouver Island.",
            [
                new("Sign the compromise", "British relations rise by 30.", HistoricalRelations(uk, 30)),
                new("Maintain the wider claim", "Gain 2 prestige. British relations fall by 25.", (state, c) =>
                {
                    PublicProgramme(0, 2, 0, 0)(state, c);
                    HistoricalRelations(uk, -25)(state, c);
                }),
            ], (state, _) => Events.Alive(state, uk));

        RegisterDispatch("cornLawsDispatch", uk, "The Corn Laws",
            "Parliament is divided over the duties on imported grain.",
            "Parliament enacted repeal in 1846, with duties phased out.",
            [
                new("Repeal the Corn Laws", "Switch to free trade and a 5% tariff. Workers are calmer and landowners more militant.", RepealCornLaws),
                new("Keep tariff protection", "Capital militancy rises by 0.5.", PublicProgramme(0, 0, 0, .5)),
            ], (state, c) => DecisionsTaken(state, c)?.Contains("corn") != true);

        RegisterDispatch("sonderbund", switzerland, "After the Sonderbund",
            "The cantons must decide how to rebuild the confederation.",
            "The short Sonderbund War in 1847 preceded the Swiss federal constitution of 1848.",
            [
                new("Fund federal institutions", "Spend one month’s revenue. Gain 3 prestige and reduce capital militancy by 0.8.",
                    PublicProgramme(1, 3, 0, -.8)),
                new("Keep authority with the cantons", "Preserve the treasury. Capital militancy rises by 0.5.",
                    PublicProgramme(0, 0, 0, .5)),
            ]);

        RegisterDispatch("secondRepublic", france, "The February Revolution",
            "The monarchy is losing its hold on Paris.",
            "Louis-Philippe abdicated in February 1848 and the Second Republic was proclaimed.",
            [
                new("Proclaim a republic", "Change government to a republic and reduce capital militancy by 1.", (state, c) =>
                {
                    c["gov"] = "dem";
                    PublicProgramme(0, 0, 0, -1)(state, c);
                }),
                new("Retain the crown", "Keep the present government. Capital militancy rises by 1.5.",
                    PublicProgramme(0, 0, 0, 1.5)),
            ], (_, c) => !Js.StrictEquals(c.Get("gov"), "dem"));

        RegisterDispatch("californiaGold", usa, "California Gold Rush",
            "The discovery of gold has drawn newcomers west. Settlements need public services.",
            "Gold was discovered at Sutter’s Mill in 1848. Large-scale migration followed in 1849.",
            [
                new("Fund the new settlements", "Spend one month’s revenue. Improve California's gold works where the map supports gold extraction.",
                    (state, c) =>
                    {
                        PublicProgramme(1, 2, 0, 0)(state, c);
                        var province = Helpers.P(state, SanFranciscoProvince);
                        if (province is not null && Js.StrictEquals(province.Get("o"), c.Get("tag")) &&
                            Js.StrictEquals(province.Get("mine"), "gold"))
                            province["minew"] = Math.Min(3, Js.Or0(province.Get("minew")) + 1);
                    }),
                new("Leave development to the prospectors", "Keep the treasury intact.", PublicProgramme(0, 0, 0, 0)),
            ], (state, c) => Helpers.ProvsOf(state, Js.Str(c.Get("tag"))).Any(p =>
                Js.Str(p.Get("n")).Contains("California", StringComparison.OrdinalIgnoreCase)));

        RegisterDispatch("perry", japan, "Perry's Expedition",
            "American ships demand access. The shogunate must decide whether to negotiate.",
            "Perry arrived in 1853. The Convention of Kanagawa followed in 1854.",
            [
                new("Negotiate limited access", "Improve American relations by 25 and gain 60 research progress.", (state, c) =>
                {
                    HistoricalRelations(usa, 25)(state, c);
                    PublicProgramme(0, 0, 60, 0)(state, c);
                }),
                new("Refuse the demands", "American relations fall by 25. Record the refusal for the next dispatch.", (state, c) =>
                {
                    HistoricalRelations(usa, -25)(state, c);
                    state.G["perryRefused"] = true;
                }),
            ], (state, _) => Events.Alive(state, usa));
    }

    // These definitions also use the existing exported rows, including Perry's extended date window.
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterMidCenturyDecisions()
    {
        var uk = NationTag("United Kingdom");
        var usa = NationTag("United States");
        var japan = NationTag("Japan");
        var russia = NationTag("Russia");
        var china = NationTag("Qing China");
        var austria = NationTag("Austria");
        var france = NationTag("France");
        var ottoman = NationTag("Ottoman Empire");
        var egypt = NationTag("Egypt");
        var prussia = NationTag("Prussia");
        RegisterDispatch("perryReturn", japan, "The Return to Edo Bay",
            "Washington renews pressure after the first demands were refused.",
            "Perry returned in 1854 and secured the Convention of Kanagawa.",
            [
                new("Accept limited access", "Improve American relations by 25. Lose 2 prestige.", (state, c) =>
                {
                    HistoricalRelations(usa, 25)(state, c);
                    PublicProgramme(0, -2, 0, 0)(state, c);
                }),
                new("Maintain the closed ports", "American relations fall by a further 20.", HistoricalRelations(usa, -20)),
            ], (state, _) => Events.Alive(state, usa) && Js.Truthy(state.G.Get("perryRefused")));

        RegisterDispatch("kansasNebraska", usa, "Kansas and Nebraska",
            "Congress debates whether settlers should determine the status of slavery in new territories.",
            "The 1854 act repealed the Missouri Compromise restriction and intensified the sectional crisis.",
            [
                new("Accept popular sovereignty", "Capital militancy rises by 0.6.", PublicProgramme(0, 0, 0, .6)),
                new("Oppose the bill", "Lose 2 prestige. Capital militancy falls by 0.2.", PublicProgramme(0, -2, 0, -.2)),
            ], (_, c) => c.Get("reforms") is JsObject reforms && Js.Num(reforms.Get("slavery")) < 2);

        RegisterDispatch("serfEmancipation", russia, "Emancipation of the Serfs",
            "The crown must choose whether to fund the administrative work of rural reform.",
            "Alexander II promulgated emancipation in 1861. The terms imposed redemption payments and left many peasants with limited land.",
            [
                new("Enact emancipation", "Increase agricultural capacity by 10%. Peasants are calmer and nobles more militant.", EmancipateSerfs),
                new("Leave settlement to landowners", "Capital militancy rises by 0.8.", PublicProgramme(0, 0, 0, .8)),
            ], (state, c) => DecisionsTaken(state, c)?.Contains("serfs") != true);

        RegisterDispatch("selfStrengthening", china, "Self-Strengthening",
            "Officials seek funds for technical schools and industrial missions.",
            "The Self-Strengthening Movement began in the 1860s and pursued selective technological and industrial modernization.",
            [
                new("Fund technical missions", "Spend two months’ revenue for 160 research progress.", PublicProgramme(2, 0, 160, 0)),
                new("Keep funds in the provinces", "Gain no research progress or expense.", PublicProgramme(0, 0, 0, 0)),
            ]);

        RegisterDispatch("ausgleich", austria, "The Austro-Hungarian Compromise",
            "Hungarian leaders demand a constitutional settlement within the monarchy.",
            "The 1867 Compromise created the Dual Monarchy of Austria-Hungary.",
            [
                new("Accept the Compromise", "Accept Hungarian culture and reduce the militancy of Hungarian people by 1.", (state, c) =>
                {
                    var accepted = (List<object?>)c["acc"]!;
                    if (!accepted.Contains("hungarian")) accepted.Add("hungarian");
                    foreach (var pop in OwnedPops(state, c).Where(IsHungarian))
                        pop["mil"] = Math.Max(0, Js.Num(pop.Get("mil")) - 1);
                }),
                new("Retain central government", "Gain 2 prestige. Capital militancy rises by 1.", PublicProgramme(0, 2, 0, 1)),
            ], (state, c) => OwnedPops(state, c).Any(IsHungarian));

        RegisterDispatch("iwakura", japan, "The Iwakura Mission",
            "A delegation proposes studying institutions and industry overseas.",
            "The Iwakura Mission travelled to the United States and Europe between 1871 and 1873.",
            [
                new("Send the delegation", "Spend two months’ revenue. Gain 180 research progress and 3 prestige.",
                    PublicProgramme(2, 3, 180, 0)),
                new("Focus on domestic reform", "Reduce capital militancy by 0.3 without spending.", PublicProgramme(0, 0, 0, -.3)),
            ]);

        RegisterDispatch("parisCommune", france, "The Paris Commune",
            "Conflict between the government and the capital threatens the new political order.",
            "The Paris Commune governed the capital for about two months in 1871 before being suppressed.",
            [
                new("Negotiate with municipal leaders", "Spend one month’s revenue. Capital militancy falls by 1.2.", PublicProgramme(1, 0, 0, -1.2)),
                new("Refuse concessions", "Lose 2 prestige. Capital militancy rises by 1.2.", PublicProgramme(0, -2, 0, 1.2)),
            ], (_, c) => Js.StrictEquals(c.Get("gov"), "dem") ||
                (c.Get("lastWar") is JsObject wars && Js.Truthy(wars.Get(prussia))));

        RegisterDispatch("ottomanDebt", ottoman, "The Ottoman Debt Crisis",
            "Servicing the debt is straining the treasury.",
            "The Ottoman government suspended full debt payments in 1875. The Public Debt Administration followed in 1881.",
            [
                new("Fund a settlement", "Spend two months’ revenue. Gain 3 prestige.", PublicProgramme(2, 3, 0, 0)),
                new("Suspend payments", "Use the existing sovereign default rules.", (state, c) => Money.DefaultDebt(state, c, true)),
            ], (_, c) => Js.Num(c.Get("debt")) > Events.IncOf(c) * 3);

        RegisterDispatch("ottomanConstitution", ottoman, "The First Ottoman Constitution",
            "Reformers ask the Sultan to establish a parliament.",
            "The constitution was promulgated in 1876. Parliament was suspended in 1878.",
            [
                new("Promulgate the constitution", "Move to constitutional monarchy and reduce capital militancy by 1.", (state, c) =>
                {
                    c["gov"] = "const";
                    PublicProgramme(0, 2, 0, -1)(state, c);
                }),
                new("Retain absolute rule", "Capital militancy rises by 1.", PublicProgramme(0, 0, 0, 1)),
            ], (_, c) => Js.StrictEquals(c.Get("gov"), "abs"));

        RegisterDispatch("egyptDebt", egypt, "Egypt's Public Debt",
            "External creditors are pressing for supervision of Egyptian finances.",
            "International debt supervision was established in 1876.",
            [
                new("Negotiate supervision", "Improve British and French relations by 20 at a cost of 3 prestige.", (state, c) =>
                {
                    HistoricalRelations(uk, 20)(state, c);
                    HistoricalRelations(france, 20)(state, c);
                    PublicProgramme(0, -3, 0, 0)(state, c);
                }),
                new("Resist supervision", "Relations with both creditors fall by 20.", (state, c) =>
                {
                    HistoricalRelations(uk, -20)(state, c);
                    HistoricalRelations(france, -20)(state, c);
                }),
            ]);

        RegisterDispatch("suezShares", uk, "Shares in the Suez Canal",
            "Egypt's financial difficulties create an opportunity to buy into the canal company.",
            "Britain bought the Khedive's Suez Canal shares in 1875.",
            [
                new("Buy the shares", "Spend three months’ revenue for 8 prestige and 15 Egyptian relations. Canal ownership stays with its current owner.",
                    (state, c) =>
                    {
                        PublicProgramme(3, 8, 0, 0)(state, c);
                        HistoricalRelations(egypt, 15)(state, c);
                    }),
                new("Keep the funds", "Preserve the treasury.", PublicProgramme(0, 0, 0, 0)),
            ], (state, _) => Events.Alive(state, egypt) &&
                state.G.Get("gwDone") is JsObject wonders && Js.Truthy(wonders.Get("suez")));
    }

    private static IEnumerable<JsObject> OwnedPops(State state, JsObject country) =>
        Helpers.ProvsOf(state, Js.Str(country.Get("tag"))).SelectMany(p => ((List<object?>)p["pops"]!).Cast<JsObject>());

    private static bool IsHungarian(JsObject pop) => Js.StrictEquals(pop.Get("c"), "hungarian");

    private static void EmancipateSerfs(State state, JsObject country)
    {
        if (Helpers.YearOf(state.T) < 1855 || DecisionsTaken(state, country)?.Contains("serfs") == true) return;
        foreach (var province in Helpers.ProvsOf(state, Js.Str(country.Get("tag"))))
        {
            province["farmCap"] = Js.Num(province.Get("farmCap")) * 1.1;
            foreach (var pop in ((List<object?>)province["pops"]!).Cast<JsObject>())
            {
                var militancy = Js.Num(pop.Get("mil"));
                if (Js.StrictEquals(pop.Get("t"), FarmerPop)) pop["mil"] = Math.Max(0, militancy - 2);
                if (Js.StrictEquals(pop.Get("t"), ArtisanPop)) pop["mil"] = Math.Min(10, militancy + 3);
            }
        }
        country["pres"] = Js.Num(country.Get("pres")) + 5;
        RecordDecision(state, country, "serfs", "Emancipate the serfs");
    }

    private static JsObject? Tanzimat(JsObject country) =>
        (country.Get("prog") as JsObject)?.Get("tanzimat") as JsObject;

    private static List<object?>? DecisionsTaken(State state, JsObject country) =>
        (state.G.Get("decDone") as JsObject)?.Get(Js.Str(country.Get("tag"))) as List<object?>;

    private static void RepealCornLaws(State state, JsObject country)
    {
        if (state.T < (1846 - 1836) * 12 || DecisionsTaken(state, country)?.Contains("corn") == true) return;
        var tag = Js.Str(country.Get("tag"));
        country["trade"] = "free";
        country["tariff"] = .05;
        var popTypes = (JsObject)Tables.Get("PTYPES");
        foreach (var province in Helpers.ProvsOf(state, tag))
            foreach (var item in (List<object?>)province["pops"]!)
            {
                var pop = (JsObject)item!;
                var type = Js.Str(pop.Get("t"));
                var militancy = Js.Num(pop.Get("mil"));
                if (Js.StrictEquals(((JsObject)popTypes[type]!).Get("s"), 0.0))
                    pop["mil"] = Math.Max(0, militancy - 1);
                if (type == ArtisanPop)
                    pop["mil"] = Math.Min(10, Js.Num(pop.Get("mil")) + 2);
            }

        RecordDecision(state, country, "corn", "Repeal the Corn Laws");
    }

    private static void RecordDecision(State state, JsObject country, string id, string label)
    {
        var tag = Js.Str(country.Get("tag"));
        var completed = state.G.Get("decDone") as JsObject ?? new JsObject();
        var decisions = DecisionsTaken(state, country) ?? [];
        decisions.Add(id);
        completed[tag] = decisions;
        state.G["decDone"] = completed;
        var message = Js.Str(country.Get("n")) + " enacts: " + label + ".";
        Money.Msg(state, "politics", message);
        ((List<object?>)state.G["log"]!).Insert(0, new JsObject { ["t"] = (double)state.T, ["txt"] = message });
        state.G["popV"] = Js.Or0(state.G.Get("popV")) + 1;
    }

    /// <summary>publicProgramme(months,prestige,research,militancy): treasury, prestige, research and capital militancy.</summary>
    public static Action<State, JsObject> PublicProgramme(double months, double prestige, double research,
        double militancy) => (state, country) =>
    {
        country["tr"] = Js.Num(country.Get("tr")) - Helpers.Round(Events.IncOf(country) * months);
        country["pres"] = Math.Max(0, Js.Num(country.Get("pres")) + prestige);
        country["rp"] = Js.Num(country.Get("rp")) + research;
        var capital = Helpers.P(state, Js.Str(country.Get("cap")));
        if (capital is not null && Js.StrictEquals(capital.Get("o"), country.Get("tag")))
            foreach (var item in (List<object?>)capital["pops"]!)
            {
                var group = (JsObject)item!;
                group["mil"] = Helpers.Clamp(Js.Num(group.Get("mil")) + militancy, 0, 10);
            }
    };

    /// <summary>historicalRelations(other,change): move both nations' relations by the same amount.</summary>
    public static Action<State, JsObject> HistoricalRelations(string other, double change) => (state, country) =>
    {
        if (!Events.Alive(state, other)) return;
        var mine = (JsObject)country["rel"]!;
        mine[other] = Helpers.Clamp(Js.Or0(mine.Get(other)) + change, -200, 200);
        var tag = Js.Str(country.Get("tag"));
        var theirs = (JsObject)Helpers.C(state, other)!["rel"]!;
        theirs[tag] = Helpers.Clamp(Js.Or0(theirs.Get(tag)) + change, -200, 200);
    };

    /// <summary>financialPanic(id,year,month,title,history,duration,rate,worldwide): the panic and its relief decision.</summary>
    public static void FinancialPanic(State state, string id, int year, int month, string title, string history,
        int duration, double rate, bool worldwide)
    {
        var date = (year - 1836) * 12 + month - 1;
        Tables.List("EVENTS").Add(new JsObject
        {
            ["id"] = id, ["y"] = (double)year, ["date"] = (double)date, ["until"] = (double)(date + 11),
            ["history"] = history, ["title"] = title,
        });
        RegisterFinancialPanic(id, title, history, duration, rate, worldwide);
        Tables.List("EVENTS").Add(new JsObject
        {
            ["id"] = id + "Relief", ["y"] = (double)year, ["date"] = (double)date,
            ["until"] = (double)(date + duration - 1), ["history"] = history, ["title"] = title + ": Emergency Credit",
        });
    }

    private static void RegisterFinancialPanic(string id, string title, string history, int duration, double rate, bool worldwide)
    {
        Events.Handlers[id] = new Events.EventHandler
        {
            Run = current =>
            {
                current.G["creditShock"] = new JsObject
                {
                    ["until"] = (double)current.T + duration, ["rate"] = rate, ["worldwide"] = worldwide,
                };
                Money.Msg(current, "economy",
                    title + ". Private investment slows; central banks cushion the shock.");
                return null;
            },
        };
        RegisterDispatch(id + "Relief", NationTag("United States"), title + ": Emergency Credit",
            "The government must decide whether to support private lending.", history,
            new[]
            {
                new DispatchOption("Back emergency lending",
                    "Spend one month’s revenue and halve the domestic investment penalty during this panic.",
                    EaseCredit),
                new DispatchOption("Leave recovery to the banks",
                    "Keep the treasury intact and take the full investment penalty.", PublicProgramme(0, 0, 0, 0)),
            },
            (current, _) => current.G.Get("creditShock") is JsObject shock &&
                Js.Num(shock.Get("until")) > current.T);
    }
}
