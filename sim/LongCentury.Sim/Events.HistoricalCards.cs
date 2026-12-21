#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static partial class Events
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterHistoricalCards()
    {
        string[] crimeaTags = ["RUS", "OTT", "GBR", "FRA"];
        RegisterHistoricalCard("crimea", _ => crimeaTags, s =>
            Alive(s, "RUS") && Alive(s, "OTT") && WarEmpty(Helpers.C(s, "RUS")!) && WarEmpty(Helpers.C(s, "OTT")!) &&
            !Js.StrictEquals(Helpers.C(s, "OTT")!.Get("sphere"), crimeaTags[0]) && Js.Num(Relations(s, "RUS").Get("OTT")) < 20,
            s =>
            {
                if (Helpers.Rng(s) < .6) Crimea(s);
                else Money.Msg(s, "diplomacy", "Russia presses the Sultan over the Holy Places and the Straits, but a settlement is found.");
            }, CrimeaCard);

        RegisterHistoricalCard("mutiny", _ => ["GBR"], s => Alive(s, "GBR") && Owns(s, "GBR", "DEL") && Owns(s, "GBR", "CAL"),
            s =>
            {
                Mutiny(s, 18);
                Money.Msg(s, "war", "The Indian Mutiny: the Company's sepoys rise in Hindustan and Bengal.");
            }, MutinyCard);

        RegisterHistoricalCard("meiji", _ => ["JAP"], s => Alive(s, "JAP") &&
            Helpers.C(s, "JAP") is { } japan && !Js.Truthy(japan.Get("civ")) && !(Js.Num(japan.Get("hold")) > s.T) &&
            (s.G.Get("ev") as JsObject)?.Get("meijiChoice") is null or JsUndefined,
            s =>
            {
                var japan = Helpers.C(s, "JAP")!;
                if (!RestoreMeiji(s, japan)) return;
                Money.Msg(s, "politics", "The Meiji Restoration begins in Japan.");
            }, MeijiCard);

        RegisterHistoricalCard("berlin", GreatPowers, s => GreatPowers(s).Length > 0 && FreeAfrica(s).Take(2).Count() == 2,
            s =>
            {
                ClaimOtherPowers(s, null, true);
                Money.Msg(s, "diplomacy", "The Berlin Conference: the powers carve up Africa among themselves.");
            }, BerlinCard);

        RegisterHistoricalCard("rjwar", _ => ["RUS", "JAP"], s =>
            Alive(s, "RUS") && Alive(s, "JAP") && WarEmpty(Helpers.C(s, "RUS")!) && WarEmpty(Helpers.C(s, "JAP")!) &&
            Js.Truthy(Helpers.C(s, "JAP")!.Get("civ")), s =>
            {
                if (Helpers.Rng(s) < .4 && MilitaryScore(s, "JAP") > MilitaryScore(s, "RUS") * .4)
                    DeclarePrestigeWar(s, "JAP", "RUS");
                else
                {
                    ChangeBilateralRelations(s, "JAP", "RUS", -15);
                    Money.Msg(s, "diplomacy", "Russia and Japan quarrel over Manchuria and Korea.");
                }
            }, RussoJapaneseCard);

        RegisterHistoricalCard("balkan", _ => ["AUS", "RUS"], s =>
            Alive(s, "AUS") && Alive(s, "RUS") && Alive(s, "OTT") && WarEmpty(Helpers.C(s, "AUS")!) &&
            WarEmpty(Helpers.C(s, "RUS")!) && IsGp(s, "AUS") && IsGp(s, "RUS"), s =>
            {
                ChangeBilateralRelations(s, "AUS", "RUS", -30);
                if (Helpers.Rng(s) < .25) DeclarePrestigeWar(s, "AUS", "RUS");
                else Money.Msg(s, "diplomacy", "The Balkan states defeat the Ottomans; Austria and Russia glare at each other across the new borders.");
            }, BalkanCard);

        RegisterHistoricalCard("boxers", _ => ["CHI"], s => Alive(s, "CHI") && Owns(s, "CHI", "PEK"), s =>
            {
                RebelsIn(s, "PEK", "CHI", 8, 1);
                Money.Msg(s, "war", "The Boxers rise in northern China against foreigners and Christians.");
            }, BoxersCard);
    }

    // Cards that branch on a nation take its tag from the card's registration list, in order.
    private static void RegisterHistoricalCard(string id, Func<State, string[]> who, Func<State, bool> condition,
        Action<State> run, Func<State, string[], JsObject> build) =>
        RegisterHistoricalCard(id, who, condition, run, state => build(state, who(state)));

    private static void RegisterHistoricalCard(string id, Func<State, string[]> who, Func<State, bool> condition,
        Action<State> run, Func<State, JsObject> build)
    {
        EventChoiceBuilders[id] = build;
        Handlers[id] = new EventHandler
        {
            Who = who, Condition = condition, Build = build,
            Run = state => { run(state); return null; },
        };
    }

    private static JsObject HistoricalCard(string title, string text, string defaultKey, params JsObject[] options) =>
        new() { ["title"] = title, ["txt"] = text, ["def"] = defaultKey, ["opts"] = options.Cast<object?>().ToList() };

    private static JsObject HistoricalOption(string key, string label, string text, Action run) =>
        new() { ["k"] = key, ["label"] = label, ["txt"] = text, ["run"] = run };

    private static string CrimeaNationTag(string name) =>
        Js.Str(((List<object?>)((JsObject)Tables.Data["WORLD"]!)["nats"]!)
            .Cast<JsObject>().First(row => Js.StrictEquals(row.Get("n"), name)).Get("tag"));

    private static JsObject CrimeaCard(State s)
    {
        const string demand = "Russia demands a protectorate over the Sultan's Christian subjects and a say over the Straits.";
        const string title = "The Eastern Question, 1853";
        if (s.Player == CrimeaNationTag("Russia"))
            return HistoricalCard(title, demand + " Britain and France may side with the Sultan.", "war",
                HistoricalOption("war", "Send the army across the Danube",
                    "War with the Ottomans, who will probably have British and French help. Prestige to be won, and lost.", () => Crimea(s)),
                HistoricalOption("talk", "Settle by treaty",
                    "No war. Relations with the Ottomans improve; we lose 2 prestige for backing away.", () =>
                    {
                        ChangePrestige(Helpers.C(s, "RUS")!, -2);
                        ChangeBilateralRelations(s, "RUS", "OTT", 25);
                    }));
        if (s.Player == CrimeaNationTag("Ottoman Empire"))
            return HistoricalCard(title, demand + " Britain and France say they will stand by us if we refuse.", "war",
                HistoricalOption("war", "Refuse and fight", "War with Russia. British and French help is likely (about 8 in 10 each).", () => Crimea(s)),
                HistoricalOption("yield", "Accept the Russian terms",
                    "No war. We lose 8 prestige and pay Russia a share of our income for three years.", () =>
                    {
                        var ottoman = Helpers.C(s, "OTT")!;
                        ChangePrestige(ottoman, -8);
                        ChangePrestige(Helpers.C(s, "RUS")!, 5);
                        var payments = ottoman.Get("owes") as List<object?> ?? [];
                        ottoman["owes"] = payments.Append(new JsObject { ["to"] = "RUS", ["share"] = .15, ["until"] = (double)s.T + 36 }).ToList();
                    }));

        var player = s.Player!;
        void Start(bool join)
        {
            var goal = new JsObject { ["k"] = "humble", ["tag"] = "OTT", ["hist"] = 1.0 };
            var war = EvWar(s, "RUS", "OTT", goal, new[] { "GBR", "FRA" }.Where(tag => tag != player).ToArray());
            if (join && war is not null && !WarSide(war, "def").Contains(player)) Diplomacy.JoinWar(s, war, player, 2);
        }
        return HistoricalCard("Russia moves on the Ottomans, 1853", demand + " Russia may go to war to get it.", "stay",
            HistoricalOption("join", "Stand with the Sultan", "If war comes we fight beside the Ottomans against Russia.", () => Start(true)),
            HistoricalOption("stay", "Stay out of it", "The war starts without us. Our relations with Russia stay as they are.", () => Start(false)));
    }

    private static JsObject MutinyCard(State s) => HistoricalCard("The Indian Mutiny, 1857",
        "The sepoys have risen across the north of India. Garrisons are cut off and a quarrel over greased cartridges has become a rebellion.", "crush",
        HistoricalOption("crush", "Crush it with force", "A large revolt breaks out in Hindustan and Bengal. Our armies must retake the towns.", () =>
        {
            Mutiny(s, 18);
            Money.Msg(s, "war", "The Indian Mutiny: the sepoys rise in Hindustan and Bengal.");
        }),
        HistoricalOption("reform", "Pardon and reform",
            "A smaller revolt. We pay three months of income and lose 2 prestige, but India settles sooner.", () =>
            {
                var country = Helpers.C(s, "GBR")!;
                Pay(country, IncOf(country) * 3);
                ChangePrestige(country, -2);
                Mutiny(s, 8);
                Money.Msg(s, "war", "The Indian Mutiny: a smaller rising in Hindustan; pardons are offered.");
            }),
        HistoricalOption("troops", "Rush troops from home",
            "Ten extra regiments arrive at once (two months of income), but the revolt is still large.", () =>
            {
                Pay(Helpers.C(s, "GBR")!, IncOf(Helpers.C(s, "GBR")!) * 2);
                Mutiny(s, 15);
                var army = Military.NewArmy(s, "GBR", "DEL", false);
                AddUnits((List<object?>)army["u"]!, "inf", 10);
                ((List<object?>)s.G["armies"]!).Add(army);
                Money.Msg(s, "war", "The Indian Mutiny: reinforcements sail for Calcutta.");
            }));

    internal static bool RestoreMeiji(State s, JsObject country)
    {
        var decision = Tables.List("DEC").Cast<JsObject>().First(row => Js.StrictEquals(row.Get("id"), "meiji"));
        return Politics.TakeMeijiDecision(s, country, decision);
    }

    private static JsObject MeijiCard(State s) => HistoricalCard("The Meiji Restoration, 1868",
        "The shogun has fallen and the young Emperor's circle holds power. They look at the steamships of the West.", "west",
        HistoricalOption("west", "Copy the West at once",
            "Japan is counted among the civilized nations now, with a constitutional government. Mills come slowly at first.",
            () => RestoreMeiji(s, Helpers.C(s, "JAP")!)),
        HistoricalOption("old", "Keep the old order",
            "No reform for ten years. We gain 4 prestige at home, but the West will call us backward and our mills wait.", () =>
            {
                var country = Helpers.C(s, "JAP")!;
                if (Js.Truthy(country.Get("civ")) || Js.Num(country.Get("hold")) > s.T) return;
                country["hold"] = (double)s.T + 120;
                ChangePrestige(country, 4);
                Money.Msg(s, "politics", "Japan restores the old order and puts off reform.");
            }));

    private static JsObject BerlinCard(State s)
    {
        var player = s.Player!;
        var country = Helpers.C(s, player)!;
        void Divide(int colonies, int relations, int prestige)
        {
            ClaimAfrica(s, country, colonies);
            if (prestige != 0) ChangePrestige(country, prestige);
            foreach (var tag in GreatPowers(s).Where(tag => tag != player))
                ChangeBilateralRelations(s, player, tag, relations);
            ClaimOtherPowers(s, player, false);
        }
        return HistoricalCard("The Berlin Conference, 1884",
            "The powers meet to divide the last free land in Africa. Each wants a share without a war over it.", "fair",
            HistoricalOption("big", "Claim all we can",
                "Two colonies start at once. Every other Great Power thinks less of us (relations down by 8).", () => Divide(2, -8, 0)),
            HistoricalOption("fair", "Back a fair division",
                "One colony starts at once, relations with the other powers improve by 6, and we gain 3 prestige.", () => Divide(1, 6, 3)),
            HistoricalOption("out", "Stay out of Africa", "No colonies, no quarrels. We save two months of income and lose 1 prestige.", () =>
            {
                country["tr"] = Js.Num(country.Get("tr")) + IncOf(country) * 2;
                ChangePrestige(country, -1);
                ClaimOtherPowers(s, player, false);
            }));
    }

    private static JsObject RussoJapaneseCard(State s, string[] tags)
    {
        const string title = "Manchuria and Korea, 1904";
        if (s.Player == tags[1])
            return HistoricalCard(title,
                "Russia's railway and fleet at Port Arthur threaten our hold on Korea. The army and navy want to strike before Russia grows stronger.", "talk",
                HistoricalOption("strike", "Strike first at Port Arthur",
                    "War with Russia, which is much larger. Great Powers may call a congress first. A win would raise our standing for good.",
                    () => DeclarePrestigeWar(s, "JAP", "RUS")),
                HistoricalOption("talk", "Offer a treaty on spheres", "Russia holds Manchuria, we hold Korea. Relations improve by 25; no war.",
                    () => ChangeBilateralRelations(s, "JAP", "RUS", 25)));

        return HistoricalCard(title, "Japan wants us out of Korea and says it will fight for it. Our railway runs deep into Manchuria.", "hold",
            HistoricalOption("hold", "Hold firm", "Relations with Japan fall by 30 and Japan may declare war. We gain 2 prestige at home.", () =>
            {
                ChangePrestige(Helpers.C(s, "RUS")!, 2);
                ChangeBilateralRelations(s, "JAP", "RUS", -30);
                if (Js.Truthy(Helpers.C(s, "JAP")!.Get("ai")) && Helpers.Rng(s) < .6) DeclarePrestigeWar(s, "JAP", "RUS");
            }),
            HistoricalOption("talk", "Divide spheres by treaty", "We leave Korea to Japan. Relations improve by 25; we lose 2 prestige.", () =>
            {
                ChangePrestige(Helpers.C(s, "RUS")!, -2);
                ChangeBilateralRelations(s, "JAP", "RUS", 25);
            }));
    }

    private static JsObject BalkanCard(State s, string[] tags)
    {
        var player = s.Player!;
        var austrian = player == tags[0];
        var other = austrian ? "RUS" : "AUS";
        var name = Js.Str(Helpers.C(s, other)!.Get("n"));
        var country = Helpers.C(s, player)!;
        var position = austrian ? "Serbia, backed by Russia, wants an Adriatic port that we cannot accept." :
            "Serbia is our client, and Austria threatens to crush it.";
        return HistoricalCard("The Balkan crisis, 1912",
            "The Balkan states have beaten the Ottomans and fallen out over the spoils. " + position + " Both our armies are on alert.", "conf",
            HistoricalOption("firm", austrian ? "Mobilize and send an ultimatum" : "Back the Slavs",
                $"Relations with {name} fall by 40. War is declared on {name}; the other powers may call a congress first. We gain 3 prestige.", () =>
                {
                    ChangePrestige(country, 3);
                    ChangeBilateralRelations(s, player, other, -40);
                    DeclarePrestigeWar(s, player, other);
                }),
            HistoricalOption("conf", "Call a conference of the powers",
                $"Both sides back off. Relations with {name} improve by 15; we lose 3 prestige.", () =>
                {
                    ChangePrestige(country, -3);
                    ChangeBilateralRelations(s, player, other, 15);
                }));
    }

    private static JsObject BoxersCard(State s)
    {
        var country = Helpers.C(s, "CHI")!;
        void PowersRespond(int prestige, int relations)
        {
            ChangePrestige(country, prestige);
            foreach (var tag in GreatPowers(s))
                ChangeBilateralRelations(s, "CHI", tag, relations);
        }

        return HistoricalCard("The Boxers, 1900",
            "A secret society blames foreigners for the nation's ills and its bands are marching on Peking. The court is split.", "crush",
            HistoricalOption("crush", "Put them down", "A small revolt near Peking. It costs one month of income and the court loses 1 prestige.", () =>
            {
                Pay(country, IncOf(country));
                ChangePrestige(country, -1);
                RebelsIn(s, "PEK", "CHI", 5, 1);
            }),
            HistoricalOption("back", "Back the Boxers", "No revolt and 5 prestige at home, but every Great Power's relations with us fall by 30.",
                () => PowersRespond(5, -30)),
            HistoricalOption("help", "Ask the powers for troops", "The powers restore order. Relations with them improve by 10 but we lose 5 prestige.",
                () => PowersRespond(-5, 10)));
    }

    private static string[] GreatPowers(State state) =>
        state.G.Get("gp") is List<object?> powers ? powers.Cast<string>().ToArray() : [];

    private static void ClaimOtherPowers(State state, string? excluded, bool mustBeAlive)
    {
        foreach (var tag in GreatPowers(state))
            if (tag != excluded && Helpers.C(state, tag) is { } country && Js.Truthy(country.Get("ai")) &&
                (!mustBeAlive || Js.Truthy(country.Get("alive")))) ClaimAfrica(state, country, 1);
    }

    private static double MilitaryScore(State state, string tag) =>
        Helpers.C(state, tag)!.Get("score") is JsObject score ? Js.Num(score.Get("mil")) : 0;

    private static void DeclarePrestigeWar(State state, string attacker, string defender) =>
        Diplomacy.DeclareWar(state, attacker, defender, new JsObject { ["k"] = "humble", ["tag"] = defender });

    private static JsObject Relations(State state, string tag) => (JsObject)Helpers.C(state, tag)!["rel"]!;

    private static void ChangeBilateralRelations(State state, string first, string second, int change)
    {
        var relations = Relations(state, first);
        relations[second] = Js.Or0(relations.Get(second)) + change;
        relations = Relations(state, second);
        relations[first] = Js.Or0(relations.Get(first)) + change;
    }

    private static void ChangePrestige(JsObject country, int change)
    {
        var prestige = Js.Num(country.Get("pres")) + change;
        country["pres"] = change < 0 ? Math.Max(0, prestige) : prestige;
    }
}
