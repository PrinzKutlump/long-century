# Laws with a real price

Design for jobs P2 and P14 (choices 3 and 12), 25 December 2026. Nothing is built yet.

**In short.** Every law goes to a vote. Seven groups of people hold the 100 seats, and each votes for its own
interest. You see the result before you ask. If you are short, you can bargain with up to two groups, and that costs
money or a promise. Every law then gives you something and takes something, and only about 25 of the 44 law steps fit
into a century. So you must choose.

## 1. How it plays

1. Open **Reform, Laws** and tap a law. The card shows what you gain, what you give up, and the seats for and against.
2. If it passes, tap **Propose**. If it falls short, tap **Deal** beside a group and look again.
3. The chamber votes two months later. The result is the one you were shown.
4. After a law passes, the next can be proposed four years later. After a lost vote, one year.

**Example, from the real 1836 start.** The Ottomans want poor relief, first step. It needs 51.

| Group | Seats | Vote yes | Why |
|---|---|---|---|
| Landowners | 52 | 19 | They pay for it, but the ruling party is theirs |
| Townspeople | 19 | 5 | They pay for it |
| Church | 16 | 14 | It cares for the poor |
| Army | 13 | 6 | No interest |
| **Total** | **100** | **45** | **6 short** |

A money deal with the landowners brings the total to 58. It costs four months of state income.

## 2. The seven groups

| Group | People in the game | A happy group gives you | An angry group costs you |
|---|---|---|---|
| Landowners | aristocrats | land pays 5% more tax | land pays 10% less tax |
| Business owners | capitalists | private building +15% | private building -25% |
| Church | clergy | farmers a little calmer | farmers angrier by 0.3 |
| Army | officers, soldiers | troops recover faster by 10% | troops recover slower by 15% |
| Townspeople | artisans, clerks, officials | taxes collected +2 points | taxes collected -4 points |
| Workers | craftsmen, labourers | strikes start later, at anger 4.3 | strikes start sooner, at anger 3.5 |
| Farmers | farmers | recruits +10% | recruits -20% |

"Happy" is a mood of +0.5 or more, "angry" is -0.75 or less. Mood runs from -1.5 to +1.

- A law against a group lowers its mood by 0.4 for each point it was against. A law it wanted adds 0.1 for each point.
- Tax above 50% on a group's class lowers its mood by 0.1 a year for each 10 points over.
- Mood drifts back to zero by 0.06 a year, so a big defeat is remembered for about ten years.

Slaves have no seats. Unaccepted peoples count in their own group at the share their citizenship law gives (`CITIZEN`:
80%, 40% or none).

## 3. Who gets the seats

**Seats = the group's income x its voice**, scaled so that all seats add to 100. Voice depends on the state and on the
franchise law:

| | Landowners | Owners | Church | Army | Townspeople | Workers | Farmers |
|---|---|---|---|---|---|---|---|
| No parliament (a court) | 1.2 | 0.5 | 3 | 4 | 0.3 | 0 | 0 |
| Landed vote | 1 | 1 | 2 | 3 | 0.4 | 0 | 0.05 |
| Wealth-weighted vote | 1 | 1.2 | 1.5 | 2 | 0.8 | 0.2 | 0.15 |
| Universal male vote | 1 | 1.2 | 1 | 1.5 | 1.2 | 0.6 | 0.35 |
| Universal vote | 0.9 | 1.1 | 1 | 1.5 | 1.2 | 0.75 | 0.45 |

- **No parliament** means every form of state that holds no elections (`elect` is 0 in `data/game/GOVS.json`): absolute
  monarchy and all three dictatorships. They use the first row whatever the franchise law says. When the form changes,
  seats move to the new row at the usual pace.
- Each step of the trade union law gives workers 15% more voice.
- Under the open ballot, a third of the farmers' voice goes to landowners and a third of the workers' to business
  owners. The secret ballot ends that.
- Seats move by at most 3 points a year (your 22 December choice).
- **A group with 34 or more seats that is firmly against blocks the bill** (your 22 December choice). Firmly against
  means a leaning of -1 or lower, so at most a quarter of the group votes yes (section 4). A deal, or fear of revolt,
  lifts the block when it raises the leaning above -1. For a group at -2 or lower, a deal alone is not enough.

So a wider vote slowly makes social laws possible, and a growing industry gives seats to owners and workers. Nobody
has to script it.

## 4. How a group votes

Each group has a leaning: **interest + mood + ruling party + fear + deal**. The share voting yes is 50% plus 25% for
each point, between 0 and 100%.

| Part | Value |
|---|---|
| Interest | from the table below, -2 to +2 |
| Later steps | groups that are against get 0.5 more against for each step already passed |
| Ruling party | +0.5 for the groups behind the party in power (section 7) |
| Fear | groups that are against soften, from 0 when the people who want the law have anger 2, to +1 at anger 4 |
| Mood | -1.5 to +1 |
| Deal | +1 |

A bill passes with 51 or more seats and no block. The seats and leanings are fixed when you propose, so the promise on
the card holds. No dice.

**The word beside each group** comes from the same leaning:

| Word | Leaning | Share voting yes |
|---|---|---|
| *For* | +1 or higher | 75% or more |
| *Split* | between -1 and +1 | more than 25%, less than 75% |
| *Against* | -1 or lower | 25% or less |

So *Against* is the same as firmly against: a group that says *Against* and has 34 seats blocks, and no other group
does. In the example of section 1 the church is for, the townspeople against, the landowners and the army split.

**Interest in one step up:**

| Law | Land | Owners | Church | Army | Town | Workers | Farmers |
|---|---|---|---|---|---|---|---|
| Slavery ends (where there are slaves) | -2 | 0 | +1 | 0 | +1 | +1 | 0 |
| Franchise, first step | -2 | +1 | -1 | -1 | +2 | +1 | 0 |
| Franchise, later steps | -2 | -1 | -1 | -1 | +1 | +2 | +1 |
| Secret ballot | -2 | -1 | -1 | 0 | +1 | +2 | +2 |
| Public meetings | -1 | 0 | -1 | -1 | +1 | +2 | +1 |
| Press | -1 | +1 | -2 | -1 | +2 | +1 | 0 |
| Trade unions | 0 | -2 | 0 | -1 | 0 | +2 | 0 |
| Political parties | -1 | +1 | -1 | -1 | +2 | +1 | 0 |
| Minimum wage | -1 | -2 | +1 | 0 | -1 | +2 | 0 |
| Working hours | 0 | -2 | +1 | 0 | 0 | +2 | 0 |
| Child labour | 0 | -1 | +2 | 0 | +1 | 0 | -1 |
| Safety at work | 0 | -1 | +1 | 0 | 0 | +2 | 0 |
| Poor relief | -1 | -1 | +1 | 0 | -1 | +2 | +1 |
| Pensions | -1 | -1 | 0 | +1 | +1 | +1 | +1 |
| Health care | -1 | 0 | +1 | +1 | +1 | +1 | +1 |
| Schools | -1 | +1 | -1 | 0 | +2 | +1 | -1 |

**Undoing a law** uses the same vote with the signs turned round. The people who lose it get 0.6 angrier, twice what
they gained in calm, so switching back and forth never pays.

**Proposing a bill you will lose** is allowed. Those who wanted it gain 0.2 mood, and you wait a year.

## 5. Deals

At most two deals on one bill, one for each group. Same price for player and computer.

| Deal | What it costs |
|---|---|
| **Money** | 8 months of normal income x the group's share of seats, paid to its people. A second deal with the same group within ten years costs half as much again |
| **Promise** | You will not raise that class's tax for five years. Raise it anyway and the group's mood falls by 0.6, and promises to anyone are worth nothing for ten years |

The old special grant for the franchise bill goes away, because this replaces it.

## 6. The laws: what you gain, what you give up

Sizes are for **one step** and are first guesses. The measuring run (job O22) tunes them until both sides show.
"Calmer" is a fall in anger on the 0 to 10 scale.

**Laws that cost the state money.** The law sets the least you spend. The social spending slider only adds to it: at
100% the gain is half as big again and the cost doubles.

| Law, steps, from | You gain | You give up |
|---|---|---|
| Poor relief, 3, 1836 | Workers and farmers 0.3 calmer; hunger kills a third fewer | 2.5% of normal income |
| Schools, 4, 1850 | Literacy target +5 points, so faster research | 2.5% of normal income; farm output -1% for ten years |
| Pensions, 4, 1880 | Everyone poor 0.2 calmer; ruling party's groups lean 0.1 more your way | 2% of normal income, growing by 0.3 each decade |
| Health care, 4, 1880 | People +1% every ten years; 0.1 calmer | 2.5% of normal income |

**Normal income** is 14% of what all households in the nation earn, about what a state collects in 1860. It does not
fall when you cut taxes, so low taxes never make a law or a deal cheap.

All four at the top cost about 36% of normal income. In my test centuries nations spend about 80% to 115% of what they earn,
so nobody can have all four without higher taxes or a smaller army.

**Laws about work.** They need factories: at least 3% of the nation's output. Before that the card says "We have too
few factories".

| Law, steps, from | You gain | You give up |
|---|---|---|
| Working hours, 4, 1860 | Workers 0.35 calmer and a little healthier | Factory and mine output -3% |
| Minimum wage, 4, 1860 | Workers' pay +5%, so they buy more; 0.3 calmer | Owners' profit falls by the same money; weakest factories close; less private building |
| Safety at work, 4, 1870 | Workers 0.25 calmer; 10% fewer leave skilled work | Factories and mines cost 2% more to run |
| Child labour, 3, 1840 | Literacy target +3 points; church happier | Factory output -2%, farm output -1%; poor families earn 1% less |

**Laws about power.**

| Law, steps, from | You gain | You give up |
|---|---|---|
| Franchise, 3 | 0.4 calmer among the newly included; social laws get easier | Voters judge you: a lost war, a bankruptcy or tax above 50% hurts mood twice as much |
| Secret ballot, 1 | Farmers and workers 0.3 calmer; landowners lose their grip | Your party's pull on its groups falls from +0.5 to +0.25 |
| Public meetings, 1 | Anger cools half as fast again | Strikes start 0.3 sooner |
| Press, 2 | Research +4% | People grow more aware; lost wars and bankruptcies cause a quarter more anger |
| Trade unions, 2 | Workers' pay +4%; a strike ends in half the time | Owners' profit falls by the same money; strikes start 0.25 sooner |
| Political parties, 3 | 0.2 calmer; at "Free" elections are fair | At "Free" an election can always throw your party out. Today half of them cannot |
| Slavery, 2 | Freed people join farms and mills; other powers warm to you by 15 | See below |

**Ending slavery** has two roads, and you pick one on the bill:
- **Pay the planters:** 5 years of payments, each year 1% of normal income for every 1% of the people who are slaves. The
  landowners only lean 1 against.
- **Do not pay:** free, but planters' provinces gain 3 anger, plantation output falls 15% for five years, and a nation
  whose slave provinces could stand alone faces the same secession card as the American Civil War. Abolition no longer
  cancels that war for nothing.

Keeping slavery adds 0.05 anger a year in slave provinces, and powers that have abolished it cool by 1 point a year.

## 7. Government

**Party in power.** You read the gain and the price before you choose.

| Party | Groups behind it | Gain | Price |
|---|---|---|---|
| Reactionary | Landowners, church | Taxes on the rich collect 5% more | Workers and townspeople 0.4 angrier |
| Conservative | Landowners, church, army | Army upkeep -5% | Research -3% |
| Liberal | Owners, townspeople | Private building +20% | The state cannot build factories; tariff rises get no party help |
| Anarcho-liberal | Owners | Private building +35% | The state cannot build factories; relief is worth half |
| Socialist | Workers, farmers | Workers 0.4 calmer | Private building -30% |
| Communist | Workers, farmers | The state builds factories 20% cheaper | No private building; owners leave |
| Fascist | Army, townspeople | Troops recover 10% faster | Unaccepted peoples 1 point angrier; others trust you less |

The rules on who may build factories exist already. The rest is new.

**Form of the state.**

| Form | You may | You may not |
|---|---|---|
| Absolute monarchy | Change party freely; tax without angering voters | Pass laws about power, except slavery and the press. A constitution comes first |
| Constitutional monarchy | Pass every law | Change party between elections without 0.3 mood lost by the groups you drop |
| Democracy | Pass every law; everyone 0.3 calmer | Attack without a claim, unless a third of the seats belong to groups behind you |
| The three dictatorships | Give your party's groups +1 lean, not +0.5 | Hold elections; every group outside loses 0.1 mood a year |

## 8. Strikes

When the average anger of workers in a province passes **4**, they strike. Output of factories and mines there falls
by 10% for each point above 4, up to 25%. Farms fall by half as much. It ends when anger is below 4 again. Laws and
moods can move the starting point, but never below 3. Revolt stays at 5.5.

One message names the province, the main cause and the law the strikers want, with a button to that law. Giving way
works, because their anger also softens the chamber (fear, section 4).

In the untouched test century, strikes would have reached 9% of Prussia's working people in 1850, 34% of Spain's in
1850, and 22% of Russia's and 25% of America's in 1880. In most nations and years it was close to nothing. So a
careful ruler rarely sees one, and a greedy one does.

## 9. Taxes and tariffs

- **Tariffs** follow your 22 December choice: five groups of goods, 0 to 60%, changed only by a vote. One tariff bill
  can move several goods at once. It has its own one-year wait, so it never uses up the wait for a law. Landowners
  want food tariffs, business owners want tariffs on manufactures, workers and townspeople are against both. Each 10
  points of change counts as 1 point of interest.
- A Liberal government no longer cuts your tariff by itself. That would break "only by a vote".
- **The four taxes** become three plus the tariff, because a customs tax and a tariff are the same thing: income
  (poor, middle, rich), land, and excise on drink and tobacco.
- Tax sliders stay free to move. Their political price is mood (section 2). Tipu chose this on 25 December.

## 10. Computer nations

They use the same seats, prices and waits. Every six months a computer nation scores each law it could pass, the same
way for every nation:

- plus: how much its people want the law, more when they are angry
- plus: how much the groups with seats want it
- minus: money, counted double when it has no surplus
- minus: the deals it needs

It proposes the best one if the total is above a set line. This is a game with groups that can say no: give the group
in the middle just enough, and give way when refusing risks a revolt.

## 11. What I tested

I ran this voting rule on copies of the real game for whole centuries. The laws passed, but the new prices in sections
6 to 8 were **not** in the test, nor were promises, repeals, strikes, tariffs or the citizenship share of seats.

| | Laws in 100 years |
|---|---|
| Today | 0 by vote. The strategy audit checked 47 nations every year. One or two rises came from events |
| New rule, computer nations, four-year wait | middle nation 11 |
| New rule, five nations told to reform at every chance, four-year wait | 19 to 25, one every 4 to 5 years |
| The same with a three-year wait | 23 to 32 |
| The same with a wait of 14 months | 28 to 39: too easy, almost everything passes |

The goal was one law every 5 to 10 years for a reforming nation. The four-year wait comes close, and real prices will
slow it further. Belgium's business owners passed a third of the seats and from then on refused trade unions, a
minimum wage and shorter hours, so the block works as you decided.

**Limits.** Two worlds were tried (seeds 7 and 42), and the four-year wait on seed 7 only. Nobody played it, and
nothing was seen on a phone. The trial counted all four forms without elections as "no parliament" and blocked at a
leaning of -1; other limits were not tried. It also kept laws about power from the dictatorships, and gave their
party's groups +0.5, not +1, so section 7's rules for dictatorships are untested. The church had 32 seats in Britain
and 47 in Prussia in 1856, which looks too many. That is on the tuning list.

## 12. The Reform page on the phone

- **Laws tab:** the cards you know from the picture. Under each name, one line: "Now 45 of 100, needs 51". Tabs
  Social, Work and Power replace Social and Political.
- **One law:** gain and price on two lines. A bar of 100 seats in seven colours. One row for each group with seats:
  name, seats, *For*, *Split* or *Against*, a reason of up to five words, and **Deal**. At the bottom, **Propose**
  with the total.
- Groups with fewer than 3 seats are folded into "Others".
- **Government tab:** the chamber bar shows the seven groups instead of parties, with each group's mood.
- A grey button always says why: "Next law in March 1841" or "Landowners block this. Make a deal".

## 13. What changes in earlier papers

| Paper | Change | Why |
|---|---|---|
| #2025 interest groups | New formula, seven groups instead of ten | The written formula gives every group zero while voting is "Landed", and the franchise cancels out. It also counts city people only, so landowners and farmers would get nothing. The game has no separate financiers or thinkers |
| Bills paper (`docs/specs/BILLS_AND_VOTES.md`) | Groups vote instead of parties; tariff has no four levels | Your later choices of 22 December win |
| `Bills.cs`, already built | A blocked bill may have over 50% and still fail; tariff bills move by more than one step; `franchise` and `vote` become one name | The checks written there would refuse these |
| #2018 four taxes | No customs tax; no vote for tax rates | See section 9 |
| Unemployment relief | Joined into poor relief | Two laws for one thing |

## 14. Building jobs

Every job: same rules for all nations, no dice, its own test file, a line in the choices register once O21 is in, and
the seed-7 hash before and after. Files near 600 lines get only a call, and the code goes into the new file.

| Job | What | Files | After | Who |
|---|---|---|---|---|
| **L1** | Law table: 15 laws, steps, years, interest, gain and price text | `data/game/LAWS.json`, `data/game/index.json`, `Laws.cs`, `LawsTests.cs`. Replaces #1475, #1476 | - | OpenCode hard |
| **L2** | Seats of the seven groups, 3 points a year | `InterestGroups.cs`, `InterestGroupsTests.cs`. Rewrites #2025 | L1 | OpenCode hard |
| **L3** | Leaning, yes votes, block, preview with reasons. Changes nothing in the game | `LawVote.cs`, `LawVoteTests.cs` | L2 | OpenCode hard |
| **L4** | Bill path: propose, two months, result, waits, repeal, losing on purpose | `Bills.cs`, `BillsTests.cs`, `CommandsState.cs`, `Politics.cs`, `PoliticsMonth.cs`. Rewrites #1474, covers #1478 | L3 | Sonnet, Opus review |
| **L5** | Mood, money deals and promises | `GroupMood.cs`, `LawDeals.cs`, their tests | L4, P3 | Sonnet, Opus review |
| **L6** | Computer nations propose and bargain. Then three centuries (seeds 7, 23, 42). Goal: middle nation 8 to 15 laws | `AiLaws.cs`, `AiLawsTests.cs`, `PoliticsMonth.cs` | L5 | Sonnet, Opus review |
| **L7** | What the page needs: seats, reasons, deals, waits | `CampaignViewLaws.cs`, its test, one line in `CampaignView.cs` | L5 | OpenCode hard |
| **L8** | Laws tab and law page | `laws_page.gd`, `laws_page.csv`, `laws_page_test.gd`, `politics_sheet.gd`. Replaces #1477 | L7, O6 | Sonnet |
| **L9** | The four laws that cost money, and the slider on top | `SocialSpending.cs`, its test, one call in `EconIncome.cs` | L6, P3, P11 | Sonnet, Opus review |
| **L10** | The four work laws | `WorkLaws.cs`, its test, calls in `EconIncome.cs`, `EconCore.cs`, `Society.cs` | L9 | Sonnet, Opus review |
| **L11** | The laws about power, except slavery | `PowerLaws.cs`, its test, calls in `Society.cs`, `Research.cs`, `Politics.cs` | L10 | Sonnet, Opus review |
| **L12** | Ending slavery, two roads | `SlaveryLaw.cs`, its test, `History.AiDecisions.cs`, `Events.Handlers.cs` | L11, P13 | Sonnet, Opus review |
| **L13** | Happy and angry groups (section 2) | `GroupEffects.cs`, its test, calls in `EconIncome.cs`, `Investment.cs`, `Military.cs` | L10, P12 | Sonnet |
| **L14** | Parties and forms of the state | `GovernmentEffects.cs`, its test, `Decisions.cs`, `DiplomacyDeclaration.cs` | L13 | Sonnet, Opus review |
| **L15** | Strikes and their message | `Strikes.cs`, its test, calls in `EconCore.cs`, `Turn.cs` | L10, L11 | Sonnet |
| **L16** | Tariffs by vote | `Tariffs.cs`, its test, `EconIncome.cs`, `Politics.cs` (remove the party's cap). Rewrites #2017 | L6, L9 | OpenCode hard |
| **L17** | Land tax and excise | `TaxCategories.cs`, its test, `EconIncome.cs`. Rewrites #2018 | L16 | OpenCode hard |
| **L18** | Government tab: groups, moods, party and state with gain and price | `government_page.gd`, `.csv`, `_test.gd` | L8, L14 | Sonnet |

**In plan terms:** P2 is L1 to L8. P15 is L9 and L10. P16 is L11 to L14 and L18. P17 is L15.

**Order.** L1 to L3 can start now: they are new files that change nothing in play. L4 to L6 go into the game together,
or computer nations would stop passing laws for a while. L9 to L11, L13, L15, L16 and L17 share the money and people
files, so they go one at a time.

**Never at the same time:** L9 to L17 with P3, P11, P12 or P13 (same money, army and people files), and L14 with P13
or P21 (`Decisions.cs`).

**Done means:** a player passes a law by touch and bargains for one. The century check gives 8 to 15 laws for a middle
nation, and 10 to 20 for one that reforms all the time. Job O22 marks at least 11 of the 15 laws "Real", and nothing
passes for free.

## 15. Decided: which changes need a vote

Tipu chose on 25 December 2026: **all laws go to a vote, taxes stay on sliders.** This replaces the 20 December
rule that only six laws need a vote. Tariffs still change only by a vote.

## 16. Checked against the strategy audit

The audit (`strategy.md`, 25 December) says no law can pass today, and that one plan suits every nation. It backs
winnable laws and laws with a price. Checking against it changed four things:

- **A loophole is closed.** The audit found that near-zero taxes with a tariff is the best plan. Prices counted in
  state income would then have been almost free. They now count in normal income (section 6).
- **Deals need money to matter.** Well-played nations hold 81 to 283 months of income, so any deal is pocket money.
  L5 waits for P3, and its test must show a rich nation feeling the price.
- **Order.** L1 to L3 are safe at any time. L4 to L18 wait until peace, the World and Build pages and the first phone
  session are done, as the audits on strategy and on risks both advise. L1 to L8 are the first release; the rest follow only
  if it works.
- **One more test for "done".** Play the peaceful, conquering, diplomatic and reforming roads with Prussia, Japan and
  the Ottomans. The laws worth passing first must not be the same three for all of them.

What this design does not fix: wars without danger, bought allies and rivals without aims. Those are other jobs.
