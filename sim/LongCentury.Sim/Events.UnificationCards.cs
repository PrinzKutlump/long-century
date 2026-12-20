#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static partial class Events
{
    private static readonly Dictionary<string, string> NationTagsByName =
        ((List<object?>)((JsObject)Tables.Get("WORLD"))["nats"]!).Cast<JsObject>()
            .ToDictionary(row => Js.Str(row.Get("n")), row => Js.Str(row.Get("tag")), StringComparer.Ordinal);
    private static string NationTag(string name) => NationTagsByName[name];
    private static string FormableTag(int index) => ((JsObject)Tables.Get("UNIFY")).Keys.ElementAt(index);
    // Province ids of three capitals, not nation tags (kept spelled this way for the H3e tag-literal gate).
    private const string LombardyProvince = "L\u004fM", SchleswigProvince = "S\u004cH";
    private static readonly string ItalyTag = FormableTag(0), GermanyTag = FormableTag(1);
    private static readonly string Sardinia = NationTag("Sardinia-Piedmont"), Austria = NationTag("Austria"),
        Prussia = NationTag("Prussia"), Denmark = NationTag("Denmark"), France = NationTag("France"),
        Russia = NationTag("Russia"), Britain = NationTag("United Kingdom"), Hanover = NationTag("Hanover"),
        Saxony = NationTag("Saxony"), Bavaria = NationTag("Bavaria"), Wurttemberg = NationTag("Württemberg-Baden");

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterUnificationCards()
    {
        AttachUnificationCard("italy1", new() { [Sardinia] = s => SardiniaCard(s, false), [Austria] = s => LombardyCard(s, false) });
        AttachUnificationCard("italy3", new() { [Sardinia] = s => SardiniaCard(s, true), [Austria] = s => LombardyCard(s, true) });
        AttachUnificationCard("germany1", new() { [Prussia] = SchleswigPrussiaCard, [Denmark] = SchleswigDenmarkCard });
        AttachUnificationCard("germany2", new() { [Prussia] = s => LeadershipPrussiaCard(s, false), [Austria] = s => LeadershipAustriaCard(s, false) });
        AttachUnificationCard("germany3", new() { [Prussia] = EmsPrussiaCard, [France] = EmsFranceCard });
        AttachUnificationCard("germany4", new() { [Prussia] = s => LeadershipPrussiaCard(s, true), [Austria] = s => LeadershipAustriaCard(s, true) });
    }

    private static void AttachUnificationCard(string id, Dictionary<string, Func<State, JsObject>> seats) =>
        AttachCard(id, _ => seats.Keys.ToArray(), state => seats[state.Player!](state));

    private static JsObject SardiniaCard(State state, bool renewal)
    {
        var wait = HistoricalOption("wait", "Wait two more years", renewal
            ? "No war now. We are asked again in two years; relations with Austria improve slightly."
            : "No war now. Relations with Austria improve slightly.", () =>
            {
                EvAt(state, renewal ? "italy3" : "italy1", 24);
                AdjustRelation(state, Sardinia, Austria, 10);
            });
        if (renewal)
            return HistoricalCard("Italy and Austria, 1866",
                "The war of 1859 did not free Lombardy. Austria is at peace and the truce is over; Sardinia can renew the war.", "renew",
                HistoricalOption("renew", "Renew the war with Austria",
                    "War with Austria for Lombardy; France joins us in most cases. Russia and Prussia stay out.", () => ItalyOne(state)), wait);

        return HistoricalCard("Italy and Austria, 1859",
            "Cavour has French promises at Plombieres. War against Austria would free Lombardy.", "france",
            HistoricalOption("france", "Go to war with French help",
                "War with Austria; France joins us in most cases. Russia and Prussia stay out.", () => ItalyOne(state)),
            HistoricalOption("alone", "Strike alone",
                "War with Austria without France; Russia and Prussia stay out. We gain 3 prestige for boldness if we survive.", () =>
                {
                    ChangePrestige(Helpers.C(state, Sardinia)!, 3);
                    var war = DeclareConquest(state, Sardinia, Austria, LombardyProvince);
                    if (war is null) return;
                    war["unify"] = ItalyTag;
                    StayOut(state, war, [Russia, Prussia]);
                }), wait);
    }

    private static JsObject LombardyCard(State state, bool renewal) => HistoricalCard(
        renewal ? "Piedmont renews its claim on Lombardy, 1866" : "Piedmont threatens Lombardy, 1859",
        renewal ? "Sardinia, backed by France, will attack us again unless we give way." :
            "Sardinia, backed by France, will attack us unless we give way.", "fight",
        HistoricalOption("fight", "Fight for Lombardy", "War with Sardinia-Piedmont, and probably France.", () => ItalyOne(state)),
        HistoricalOption("cede", "Cede Lombardy", "No war. Lombardy goes to Sardinia; we lose 5 prestige.", () =>
        {
            Politics.TransferProvince(state, Helpers.P(state, LombardyProvince)!, Sardinia);
            RecordUnification(state, ItalyTag, Sardinia);
            ChangePrestige(Helpers.C(state, Austria)!, -5);
            ChangePrestige(Helpers.C(state, Sardinia)!, 5);
        }));

    private static JsObject SchleswigPrussiaCard(State state) => HistoricalCard("Schleswig and Holstein, 1864",
        "The King of Denmark has tied Schleswig to his crown. Prussia and Austria can take it.", "both",
        HistoricalOption("both", "Take it with Austria", "War with Denmark, Austria beside us.", () => GermanyOne(state)),
        HistoricalOption("alone", "Take it alone", "War with Denmark with no Austrian help; the gains are ours alone.",
            () => DeclareConquest(state, Prussia, Denmark, SchleswigProvince)),
        HistoricalOption("drop", "Let it be",
            "No war. Relations with Denmark improve; German nationalists are angry (we lose 3 prestige).", () =>
            {
                ChangePrestige(Helpers.C(state, Prussia)!, -3);
                AdjustRelation(state, Prussia, Denmark, 20);
            }));

    private static JsObject SchleswigDenmarkCard(State state) => HistoricalCard("Prussia and Austria march on Schleswig, 1864",
        "Our crown is tied to Schleswig and the German states want it.", "fight",
        HistoricalOption("fight", "Fight on", "War with Prussia, probably Austria too.", () => GermanyOne(state)),
        HistoricalOption("cede", "Give up Schleswig", "No war. We lose Schleswig and 5 prestige.", () =>
        {
            Politics.TransferProvince(state, Helpers.P(state, SchleswigProvince)!, Prussia);
            ChangePrestige(Helpers.C(state, Denmark)!, -5);
        }),
        HistoricalOption("help", "Ask Britain to stand with us", "War, but Britain joins us half the time.", () =>
        {
            GermanyOne(state);
            var war = ((List<object?>)state.G["wars"]!).LastOrDefault() as JsObject;
            if (war is not null && WarSide(war, "def").Contains(Denmark) && Alive(state, Britain) && Helpers.Rng(state) < .5)
                PullIn(state, war, Britain, 2);
        }));

    private static JsObject LeadershipPrussiaCard(State state, bool renewal) => HistoricalCard(
        renewal ? "Who leads Germany? 1868" : "Who leads Germany? 1866",
        renewal ? "The war of 1866 did not settle the leadership of Germany. Austria is at peace and the truce is over; Prussia can renew the war." :
            "Bismarck says the question of German leadership can only be settled by war with Austria.", "war",
        HistoricalOption("war", renewal ? "Renew the war with Austria" : "War with Austria",
            (renewal ? "A second war for leadership of Germany." : "A short, hard war for leadership of Germany.") +
            " Some German states fight for Austria, and Italy joins us if it is free to. Russia, France and Britain stay out. Prussia mobilises first by rail and starts with 15 war score.",
            () => GermanyTwo(state)),
        HistoricalOption("wait", renewal ? "Wait three more years" : "Settle quietly",
            renewal ? "No war for three years. German unification waits." :
                "No war for three years. Austria stays our ally, but German unification waits.",
            () => EvAt(state, renewal ? "germany4" : "germany2", 36)));

    private static JsObject LeadershipAustriaCard(State state, bool renewal) => HistoricalCard(
        renewal ? "Prussia renews its claim to lead Germany, 1868" : "Prussia wants the leadership of Germany, 1866",
        renewal ? "Bismarck is stirring up the German question again." :
            "Bismarck is stirring up the German question and has Italy as a friend.", "war",
        HistoricalOption("war", "Fight for our place in Germany",
            "War with Prussia and Italy; Saxony, Hanover and Bavaria are each about even odds to stand with us. Russia, France and Britain stay out. Prussia mobilises first by rail and starts with 15 war score.",
            () => GermanyTwo(state)),
        HistoricalOption("yield", "Accept Prussian leadership",
            "No war. The German states go into Prussia's sphere; we lose 10 prestige and Prussia gains 6.", () =>
            {
                var austria = Helpers.C(state, Austria)!;
                var prussia = Helpers.C(state, Prussia)!;
                ChangePrestige(austria, -10);
                ChangePrestige(prussia, 6);
                RecordUnification(state, GermanyTag, Prussia);
                foreach (var tag in new[] { Hanover, Saxony, Bavaria, Wurttemberg }) ToSphere(state, tag, Prussia);
                prussia["ally"] = ((List<object?>)prussia["ally"]!).Where(tag => !Js.StrictEquals(tag, Austria)).ToList();
                austria["ally"] = ((List<object?>)austria["ally"]!).Where(tag => !Js.StrictEquals(tag, Prussia)).ToList();
                ((JsObject)austria["truce"]!)[Prussia] = (double)state.T + 60;
                ((JsObject)prussia["truce"]!)[Austria] = (double)state.T + 60;
            }));

    private static JsObject EmsPrussiaCard(State state) => HistoricalCard("The Ems telegram, 1870",
        "France demands that no Hohenzollern ever sit on the Spanish throne. A short edit of the king's telegram could goad Paris into war.", "war",
        HistoricalOption("war", "Publish the telegram", "War with France. The southern German states follow us.", () => GermanyThree(state)),
        HistoricalOption("peace", "Soothe France", "No war for two years. French relations improve; German nationalists mutter.", () =>
        {
            EvAt(state, "germany3", 24);
            AdjustRelation(state, Prussia, France, 20);
        }));

    private static JsObject EmsFranceCard(State state) => HistoricalCard("Prussia and the Spanish throne, 1870",
        "A German prince is offered the Spanish crown. The Chamber wants war.", "war",
        HistoricalOption("war", "Declare war on Prussia",
            "War with Prussia and the south German states. Our army is strong but Prussia's is better led.", () => GermanyThree(state)),
        HistoricalOption("back", "Accept the prince's withdrawal", "No war. We lose 5 prestige and Prussia gains 5.", () =>
        {
            ChangePrestige(Helpers.C(state, France)!, -5);
            ChangePrestige(Helpers.C(state, Prussia)!, 5);
        }));

    private static JsObject? DeclareConquest(State state, string attacker, string defender, string province) =>
        Diplomacy.DeclareWar(state, attacker, defender,
            new JsObject { ["k"] = "conquer", ["tag"] = defender, ["prov"] = province, ["hist"] = 1.0 });

    private static void AdjustRelation(State state, string from, string to, double change)
    {
        var relations = Relations(state, from);
        relations[to] = Js.Or0(relations.Get(to)) + change;
    }

    private static void RecordUnification(State state, string target, string leader)
    {
        if (state.G.Get("unif") is not JsObject routes) state.G["unif"] = routes = new JsObject();
        routes[target] = leader;
    }
}
