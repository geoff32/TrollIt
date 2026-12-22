import { cookies } from "next/headers";

export interface AuthenticatedUser {
  id: string;
  trollNumber: string;
  displayName: string;
}

export interface TrollCharacteristic {
  value: number;
  bonusMalus: number;
  magicalBonusMalus: number;
}

export interface TrollTalent {
  id: number;
  name: string;
  levels: number[];
  bonus: number;
}

export interface TrollFly {
  id: string;
  name: string;
  type: string;
  age: string;
  presence: string;
  effect: string;
}

export interface TrollBonusMalus {
  name: string;
  type: string;
  effect: string;
  duration: string;
}

export interface TrollEquipment {
  id: string;
  equipmentPosition: number;
  equipmentPositionName: string;
  type: string;
  isIdentified: boolean;
  name: string;
  magic: string;
  description: string;
  weight: string;
  solidity: string;
}

export interface TrollViewEntity {
  id: number;
  name: string | null;
  x: number;
  y: number;
  n: number;
  category: "troll" | "monstre" | "tresor" | "lieu" | "champignon";
  race?: string | null;
  shortRaceName?: string | null;
  level?: number | null;
  family?: string | null;
  monsterBaseName?: string | null;
  guildName?: string | null;
  diplomaticRelation?: "ally" | "enemy" | null;
}

export interface TrollView {
  entities: TrollViewEntity[];
  origin: { horizontalSight: number; x: number; y: number; n: number };
  retrievedAt: string;
}

export interface TrollDiplomacyRelation {
  targetType: "T" | "G";
  targetId: number;
  relation: "ally" | "enemy";
  targetName?: string | null;
}

export interface PublicGuildDiplomacyRelation extends TrollDiplomacyRelation {
  guildId: number;
  guildName: string | null;
  targetName: string | null;
  relationName: string;
  level: number;
}

export interface TrollDiplomacy {
  guildRelations: PublicGuildDiplomacyRelation[];
  customRelations: TrollDiplomacyRelation[];
}

export interface TrollProfile {
  trollId: number;
  name: string;
  race: string;
  shortRaceName: string;
  level: number;
  retrievedAt: string;
  spells: TrollTalent[];
  skills: TrollTalent[];
  flies: TrollFly[];
  fliesRetrievedAt: string | null;
  bonusMaluses: TrollBonusMalus[];
  equipment: TrollEquipment[];
  equipmentRetrievedAt: string | null;
  situation: {
    x: number;
    y: number;
    n: number;
    dla: number;
    actionPoints: number;
    exhaustion: { value: number; bonusMalus: number };
    dodgeAttempts: number;
    camouflaged: boolean;
    invisible: boolean;
    intangible: boolean;
    counterAttackCount: number;
    paradeCount: number;
    hits: number;
    glue: boolean;
    underground: boolean;
    course: number;
    levitation: number;
    retreatDirections: string;
  };
  characteristics: {
    attack: TrollCharacteristic;
    dodge: TrollCharacteristic;
    damage: TrollCharacteristic;
    regeneration: TrollCharacteristic;
    maximumHealth: TrollCharacteristic;
    currentHealth: TrollCharacteristic;
    sight: TrollCharacteristic;
    magicResistance: TrollCharacteristic;
    magicMastery: TrollCharacteristic;
    armor: TrollCharacteristic;
    delay: TrollCharacteristic;
    weight: TrollCharacteristic;
    concentration: TrollCharacteristic;
    injuryPenaltyMinutes: number;
  };
}

export interface TrollScriptCallUsage {
  dynamic: { callsLast24Hours: number; limit: number };
  static: { callsLast24Hours: number; limit: number };
  counters: { callsLast24Hours: number; limit: number };
  limits: { dynamicLimit: number; staticLimit: number; counterLimit: number };
}

export interface TrollGroup {
  id: string;
  name: string;
  createdAt: string;
  role: "member" | "administrator" | "owner";
}

export interface TrollHuntingGroup {
  id: string;
  name: string;
  createdAt: string;
  type: "shared" | "private";
  canManage: boolean;
  groups: { id: string; name: string }[];
  trollUserIds: string[];
}

export interface TrollGroupFavorite {
  type: "group" | "sharedHuntingGroup" | "privateHuntingGroup";
  id: string;
}

export interface TrollGroupMember {
  userId: string;
  displayName: string;
  trollNumber: string;
  role: TrollGroup["role"];
}

export interface TrollGroupInvitation {
  id: string;
  createdAt: string;
  expiresAt: string;
  inviteCode: string;
}

export interface SharedGroupProfile {
  userId: string;
  trollId: number;
  name: string;
  race: string;
  shortRaceName: string;
  level: number;
  actionPoints: number;
  dla: number;
  situation?: TrollProfile["situation"];
  retrievedAt: string;
  position: { x: number; y: number; n: number };
  exhaustion: { value: number; bonusMalus: number };
  characteristics: TrollProfile["characteristics"];
  spells: TrollTalent[];
  skills: TrollTalent[];
  flies: TrollFly[];
  fliesRetrievedAt: string | null;
  bonusMaluses: TrollBonusMalus[];
  equipment: TrollEquipment[];
  equipmentRetrievedAt: string | null;
}

export async function getCurrentUser(): Promise<AuthenticatedUser | null> {
  const cookieHeader = (await cookies()).toString();
  const response = await fetch(
    `${process.env.TROLLIT_API_URL ?? "http://localhost:5093"}/api/users/me`,
    {
      headers: { cookie: cookieHeader },
      cache: "no-store",
    },
  );
  if (response.status === 401) return null;
  if (!response.ok) {
    throw new Error(`Impossible de vérifier la session (HTTP ${response.status}).`);
  }
  return (await response.json()) as AuthenticatedUser;
}

export async function getCurrentTrollProfile(): Promise<TrollProfile | null> {
  const cookieHeader = (await cookies()).toString();
  const response = await fetch(
    `${process.env.TROLLIT_API_URL ?? "http://localhost:5093"}/api/trolls/profile`,
    {
      headers: { cookie: cookieHeader },
      cache: "no-store",
    },
  );
  if (response.status === 404) return null;
  if (response.status === 401) return null;
  if (!response.ok) {
    throw new Error(`Impossible de récupérer le profil (HTTP ${response.status}).`);
  }
  return (await response.json()) as TrollProfile;
}
