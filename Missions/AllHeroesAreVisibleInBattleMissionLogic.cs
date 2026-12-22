using System.Collections.Generic;
using SandBox.Tournaments.MissionLogics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.TournamentGames;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace AllHeroesAreVisibleInBattle.Missions;

// AHAVIB-FEATURE: Finds companions, friendly lords, enemy lords, the game's real formation captains and the general of every friendly team in campaign battles | gate: always
internal class AllHeroesAreVisibleInBattleMissionLogic : MissionLogic
{
    public static AllHeroesAreVisibleInBattleMissionLogic? Instance { get; set; }

    public readonly List<Agent> MissionCompanionAgents;
    public readonly List<Agent> MissionFriendlyLordAgents;
    public readonly List<Agent> MissionEnemyLordAgents;
    public readonly List<Agent> MissionFormationCaptainAgents;
    public readonly List<Agent> MissionArmyGeneralAgents;
    private readonly TournamentBehavior? _tournamentBehavior;
    private readonly TournamentMatch? _currentMatch;

    public AllHeroesAreVisibleInBattleMissionLogic()
    {
        AllHeroesAreVisibleInBattleMissionLogic.Instance = this;
        MissionFriendlyLordAgents = new List<Agent>();
        MissionCompanionAgents = new List<Agent>();
        MissionEnemyLordAgents = new List<Agent>();
        MissionFormationCaptainAgents = new List<Agent>();
        MissionArmyGeneralAgents = new List<Agent>();
        _tournamentBehavior = null;
        _currentMatch = null;
    }

    public override void OnDeploymentFinished()
    {
        base.OnDeploymentFinished();
        
        if (Campaign.Current == null || GameNetwork.IsMultiplayer)
            return;
        
        this.GetAllNemesisFromBattle();
        this.GetAllMissionCompanions();
        this.GetAllMissionFriendlyLords();
        this.GetAllFormationCaptainsAndGeneral();
    }

    public override void OnClearScene() => ClearAgents();

    internal void ClearAgents()
    {
        MissionEnemyLordAgents.Clear();
        MissionCompanionAgents.Clear();
        MissionFriendlyLordAgents.Clear();
        MissionFormationCaptainAgents.Clear();
        MissionArmyGeneralAgents.Clear();
    }

    private const float RescanInterval = 20f;
    private float _rescanTimer;
    private bool _firstScanFlag = true;

    // AfterStart, not OnBehaviorInitialize: Mission.AfterStart initializes the behaviors before the submodules add theirs (this one).
    public override void AfterStart()
    {
        base.AfterStart();
        Mission.FormationCaptainChanged += OnFormationCaptainChanged;
    }

    protected override void OnEndMission()
    {
        Mission.FormationCaptainChanged -= OnFormationCaptainChanged;
        base.OnEndMission();
    }

    // Captains change during a battle (Battle Boosts appoints them, a captain falls): rescan on the next tick, not after 20 s.
    private void OnFormationCaptainChanged(Formation formation) => _rescanTimer = RescanInterval;
    
    public override void OnMissionModeChange(MissionMode oldMissionMode, bool atStart)
    {
        base.OnMissionModeChange(oldMissionMode, atStart);

        if (Helpers.IsCombatMode(Mission.Mode))
            _rescanTimer = RescanInterval;
    }

    public override void OnMissionTick(float dt)
    {
        base.OnMissionTick(dt);
        
        if (Campaign.Current == null || GameNetwork.IsMultiplayer)
            return;

        if (!Helpers.IsCombatMode(Mission.Mode))
            return;

        if (_firstScanFlag) {
            _rescanTimer = RescanInterval - 1;
            _firstScanFlag = false;
        }

        _rescanTimer += dt;

        if (_rescanTimer < RescanInterval)
            return;

        _rescanTimer = 0f;

        OnClearScene();

        this.GetAllNemesisFromBattle();
        this.GetAllMissionCompanions();
        this.GetAllMissionFriendlyLords();
        this.GetAllFormationCaptainsAndGeneral();
    }
    
    public override void OnAgentBuild(Agent agent, Banner banner)
    {
        if (agent == null || !agent.IsHuman || agent.Character == null || !agent.Character.IsHero)
            return;

        _rescanTimer = RescanInterval;   // rescan on the next tick
    }

    public void GetAllNemesisFromBattle()
    {
        Team playerTeam = Mission.Current.PlayerTeam;

        if (playerTeam == null)
            return;

        for (int t = 0; t < Mission.Current.Teams.Count; t++)
        {
            Team team = Mission.Current.Teams[t];

            if (!team.IsEnemyOf(playerTeam))
                continue;

            MBReadOnlyList<Agent> agents = team.ActiveAgents;

            for (int i = 0; i < agents.Count; i++)
            {
                Agent agent = agents[i];

                if (!agent.IsHuman || agent.Character == null || !agent.Character.IsHero)
                    continue;

                if (Helpers.GetAgentHero(agent) != null && !MissionEnemyLordAgents.Contains(agent))
                    MissionEnemyLordAgents.Add(agent);
            }
        }
    }

    public void GetAllMissionCompanions()
    {
        if (Mission.Current == null)
            return;

        if (Mission.Current.PlayerTeam == null)
            return;

        foreach (Agent agent in Mission.Current.PlayerTeam.ActiveAgents)
        {
            if (agent.IsHuman && agent.Character != null && agent.Character.IsHero && agent != Agent.Main)
            {
                Hero? hero = Helpers.GetAgentHero(agent);

                bool isCompanion = hero != null && hero.IsPlayerCompanion && (hero.Clan == null || hero.Clan.Leader != hero);
                bool isPlayerClanMember = hero != null && Hero.MainHero != null && hero.Clan == Hero.MainHero.Clan;

                if ((isCompanion || isPlayerClanMember) && !this.MissionCompanionAgents.Contains(agent))
                {
                    MissionCompanionAgents.Add(agent);
                }
            }
        }
    }

    public void GetAllMissionFriendlyLords()
    {
        if (Mission.Current == null)
            return;

        if (Mission.Current.PlayerAllyTeam == null && Mission.Current.PlayerTeam == null)
            return;

        if (Mission.Current.PlayerAllyTeam != null)
        {
            foreach (Agent agent in Mission.Current.PlayerAllyTeam.ActiveAgents)
            {
                if (agent == null || agent == Agent.Main || !agent.IsHuman)
                    continue;

                if (agent.Character != null && agent.Character.IsHero)
                {
                    Hero? hero = Helpers.GetAgentHero(agent);

                    if (hero == null)
                        continue;

                    bool isPlayerClanMember = Hero.MainHero != null && hero.Clan == Hero.MainHero.Clan;

                    if (!hero.IsPlayerCompanion && !isPlayerClanMember && !this.MissionFriendlyLordAgents.Contains(agent))
                    {
                        MissionFriendlyLordAgents.Add(agent);
                    }
                }
            }
        }

        if (Mission.Current.PlayerTeam != null)
        {
            foreach (Agent agent in Mission.Current.PlayerTeam.ActiveAgents)
            {
                if (agent == null || agent == Agent.Main || !agent.IsHuman)
                    continue;

                if (agent.Character != null && agent.Character.IsHero)
                {
                    Hero? hero = Helpers.GetAgentHero(agent);

                    if (hero == null)
                        continue;

                    bool isPlayerClanMember = Hero.MainHero != null && hero.Clan == Hero.MainHero.Clan;

                    if (!hero.IsPlayerCompanion && !isPlayerClanMember && !this.MissionFriendlyLordAgents.Contains(agent))
                    {
                        MissionFriendlyLordAgents.Add(agent);
                    }
                }
            }
        }
    }

    public void GetAllFormationCaptainsAndGeneral()
    {
        if (Mission.Current == null)
            return;

        MissionFormationCaptainAgents.Clear();
        MissionArmyGeneralAgents.Clear();

        // Every friendly team: parties outside the player's army (allies) fight in a team of their own, with their own general.
        AddFriendlyTeamRoles(Mission.Current.PlayerTeam);
        AddFriendlyTeamRoles(Mission.Current.PlayerAllyTeam);
    }

    // The team's general and the game's real formation captains (Formation.Captain): heroes or troops, set by the game, by order of
    // battle or by other mods (Battle Boosts adopts Immersive Battlefields' picks). Never the player. The view's colour order decides
    // when an agent is in several lists.
    private void AddFriendlyTeamRoles(Team? team)
    {
        if (team == null)
            return;

        Agent? general = team.GeneralAgent;
        if (general != null && general != Agent.Main && general.IsActive() && IsFriendlyToPlayer(general) && !MissionArmyGeneralAgents.Contains(general))
            MissionArmyGeneralAgents.Add(general);

        MBList<Formation> formations = team.FormationsIncludingEmpty;
        for (int i = 0; i < formations.Count; i++)
        {
            Formation formation = formations[i];
            if (formation.CountOfUnits == 0)
                continue;

            Agent? captain = formation.Captain;
            if (captain != null && captain != Agent.Main && captain.IsActive() && IsFriendlyToPlayer(captain) && !MissionFormationCaptainAgents.Contains(captain))
                MissionFormationCaptainAgents.Add(captain);
        }
    }

    private static bool IsFriendlyToPlayer(Agent agent)
    {
        Team? playerTeam = Mission.Current?.PlayerTeam;
        Team? agentTeam = agent.Team;

        // Team.Invalid (hideout boss duel bystanders) has no MBTeam.Mission, IsFriendOf/IsEnemyOf would NRE on it
        return playerTeam is { IsValid: true } && agentTeam is { IsValid: true } && agentTeam.IsFriendOf(playerTeam);
    }

    public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow killingBlow)
    {
        for (int i = 0; i < this.MissionEnemyLordAgents.Count; i++)
        {
            if (this.MissionEnemyLordAgents[i] == affectedAgent)
            {
                this.MissionEnemyLordAgents.RemoveAt(i);
                break;
            }
        }

        for (int j = 0; j < this.MissionCompanionAgents.Count; j++)
        {
            if (this.MissionCompanionAgents[j] == affectedAgent)
            {
                this.MissionCompanionAgents.RemoveAt(j);
                break;
            }
        }

        for (int k = 0; k < this.MissionFriendlyLordAgents.Count; k++)
        {
            if (this.MissionFriendlyLordAgents[k] == affectedAgent)
            {
                this.MissionFriendlyLordAgents.RemoveAt(k);
                break;
            }
        }

        for (int l = 0; l < this.MissionFormationCaptainAgents.Count; l++)
        {
            if (this.MissionFormationCaptainAgents[l] == affectedAgent)
            {
                this.MissionFormationCaptainAgents.RemoveAt(l);
                break;
            }
        }

        for (int g = 0; g < MissionArmyGeneralAgents.Count; g++)
        {
            if (MissionArmyGeneralAgents[g] == affectedAgent)
            {
                MissionArmyGeneralAgents.RemoveAt(g);
                break;
            }
        }
    }
}
