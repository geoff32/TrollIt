import type { Metadata } from "next";
import { redirect } from "next/navigation";
import DashboardHeader from "@/components/dashboard-header";
import { getCurrentUser } from "@/lib/current-user";

export const metadata: Metadata = {
  title: "Aide — TrollIt",
  description: "Guide d'utilisation de TrollIt.",
};

export default async function HelpPage() {
  const user = await getCurrentUser();
  if (!user) redirect("/connexion");

  return (
    <div className="dashboard-shell">
      <DashboardHeader displayName={user.displayName} activePage="help" />
      <main className="dashboard-content help-page-content">
        <div className="welcome-row">
          <div>
            <span className="eyebrow">GUIDE · UTILISER TROLLIT</span>
            <h1>Centre d&apos;aide<span className="welcome-mark">.</span></h1>
            <p className="muted">Retrouvez les principales fonctions de votre espace TrollIt.</p>
          </div>
        </div>

        <div className="help-layout">
          <aside className="help-nav" aria-label="Sommaire de l'aide">
            <span className="eyebrow">SOMMAIRE</span>
            <nav>
              <a href="#compte">Compte</a>
              <a href="#tableau-de-bord">Tableau de bord</a>
              <a href="#mouches">Mouches</a>
              <a href="#vue-tactique">Vue tactique</a>
              <a href="#groupes">Groupes d&apos;accès</a>
              <a href="#partages">Profils partagés</a>
              <a href="#chasse">Groupes de chasse</a>
              <a href="#diplomatie">Diplomatie</a>
              <a href="#confidentialite">Confidentialité</a>
            </nav>
          </aside>

          <article className="help-content">
            <section id="compte">
              <span className="eyebrow">COMPTE PERSONNEL</span>
              <h2>Créer un compte et se connecter<span className="welcome-mark">.</span></h2>
              <p>Depuis l&apos;inscription, renseignez le numéro de votre troll, son mot de passe restreint MountyHall et un mot de passe TrollIt d&apos;au moins 12 caractères.</p>
              <p>Pour générer le mot de passe restreint, connectez-vous à MountyHall, ouvrez <strong>Options</strong>, puis <strong>Options Trõll</strong>, et choisissez <strong>Générer/Révoquer un code d&apos;accès spécifique pour les applications externes</strong>. Utilisez le code généré pour les scripts publics. Consultez la <a href="https://sp.mountyhall.com/hashing.php" target="_blank" rel="noreferrer">marche à suivre officielle de MountyHall</a>.</p>
              <p>Utilisez un mot de passe restreint dédié aux scripts publics, jamais votre mot de passe principal MountyHall. TrollIt vérifie les informations à l&apos;inscription avec le profil public du troll.</p>
              <p>En cas d&apos;oubli du mot de passe TrollIt, utilisez le lien <strong>Mot de passe oublié ?</strong> sur la page de connexion. Le numéro de troll et son mot de passe restreint MountyHall permettent de choisir un nouveau mot de passe TrollIt. Après vérification auprès de MountyHall, le mot de passe restreint fourni remplace également celui enregistré dans TrollIt.</p>
              <p>La connexion utilise le numéro du troll et le mot de passe TrollIt. Cliquez sur <strong>Quitter</strong> dans la barre supérieure pour fermer la session.</p>
              <p>Depuis <strong>Profil</strong>, la section <strong>Sécurité · Accès</strong> permet de modifier le mot de passe TrollIt en saisissant le mot de passe actuel, ou de remplacer le mot de passe restreint MountyHall. Le nouveau mot de passe restreint est vérifié auprès de MountyHall avant d&apos;être enregistré. Ces deux actions sont réservées à la session connectée.</p>
            </section>

            <section id="tableau-de-bord">
              <span className="eyebrow">PROFIL · ACTUALISATION · COMPTEURS</span>
              <h2>Tableau de bord<span className="welcome-mark">.</span></h2>
              <p>La page d&apos;accueil affiche le nom, le numéro, la race, le niveau, la position, les points de vie, la fatigue, la date de dernière actualisation, les caractéristiques, les bonus et malus actifs, les talents, les compétences et les sorts du troll.</p>
              <p>La durée du tour tient compte des bonus/malus physiques et magiques, du poids et du malus de blessure. Celui-ci représente 250 minutes multipliées par la proportion de PV manquants. Cette durée permet d&apos;estimer la prochaine DLA.</p>
              <p>Le bouton d&apos;actualisation du profil récupère les données depuis les scripts publics MountyHall. L&apos;ancien profil reste disponible si la récupération échoue.</p>

              <h3>État et actions programmées</h3>
              <p>Dans l&apos;en-tête du profil, les pictogrammes indiquent les états actifs : camouflage, invisibilité, intangibilité, glue, position à terre, course et lévitation. Survolez ou sélectionnez un pictogramme pour afficher sa signification.</p>
              <p>Une autre icône indique les actions programmées : contre-attaques, parades et directions de retraite. Ces informations proviennent de la dernière récupération du profil.</p>

              <h3>Bonus et malus</h3>
              <p>Dans la section <strong>Bonus et malus actifs</strong>, <strong>Actualiser les bonus/malus</strong> récupère uniquement cette liste via <code>SP_Bonusmalus.php</code>. Cette action ne rafraîchit pas les autres données du profil.</p>

              <h3>Équipement</h3>
              <p>Dans la section <strong>Équipement</strong>, <strong>Actualiser l&apos;équipement</strong> récupère uniquement les objets via <code>SP_Equipement.php</code>. Les objets portés sont mis en évidence et présentés par emplacement ; les autres objets sont regroupés par type. Chaque fiche indique la magie, la description, le poids en minutes et la solidité.</p>

              <h3 id="mouches">Mouches</h3>
              <p>La section <strong>Mouches</strong> du profil personnel et du détail d&apos;un profil partagé présente les mouches récupérées auprès de MountyHall. Chaque fiche indique son nom, son type, son âge, sa présence et l&apos;effet associé au type. La date de dernière mise à jour est affichée près du bouton d&apos;actualisation.</p>
              <p>Utilisez <strong>Actualiser les mouches</strong> pour récupérer uniquement cette liste via <code>SP_Mouche.php</code>. Cette actualisation ne rafraîchit pas les autres informations du profil. Les mouches apparaissent également dans le partage du profil selon les droits d&apos;accès définis par son propriétaire.</p>
              <p>Les effets associés aux types sont : Crobate (Attaque +1), Lunettes (Vue +1), Miel (Régénération +1), Nabolisant (Dégâts +1), Rivatant (Durée du tour −20 minutes), Telaite (Points de vie +5), Vertie (Esquive +1) et Xidant (Armure +1).</p>
              <p>Héros et Carnation n&apos;apportent aucun bonus (récompense de mission pour Héros ; réincarnation ou filiation pour Carnation). Pogée donne un bonus de trois mouches ; à partir du niveau 60, ses bonus varient selon le troll. Tentive donne Concentration +1 % (récompense de quête), Niversaire donne RM +5 % et MM +5 %, et N&apos;hoyël accorde un bonus pendant la période de Noël.</p>

              <h3>Appels aux scripts</h3>
              <p>Depuis <strong>Profil</strong>, vous pouvez consulter la consommation des dernières 24 heures et définir des limites inférieures aux maxima MountyHall : 24 appels dynamiques, 10 statiques et 4 appels au compteur <code>SP_Appels</code>.</p>
              <p>La consommation est indiquée sous la forme « appels effectués / limite appliquée ». Chaque limite peut être réduite jusqu&apos;à zéro, mais pas relevée au-dessus du maximum officiel. Lorsqu&apos;une limite est atteinte, les nouveaux appels de la catégorie sont refusés jusqu&apos;à ce que des appels sortent de la fenêtre des dernières 24 heures.</p>
              <p>La section des compteurs reste visible directement dans le profil personnel et les profils partagés autorisés ; elle n&apos;est plus masquée dans une section repliable.</p>
              <p>Les compteurs antérieurs à l&apos;activation du suivi horodaté ne permettent pas de reconstituer une fenêtre glissante : ils débutent à la mise en service de cette fonction. Consultez aussi la <a href="https://sp.mountyhall.com/" target="_blank" rel="noreferrer">documentation des scripts publics MountyHall</a>.</p>
            </section>

            <section id="vue-tactique">
              <span className="eyebrow">CARTE · ENVIRONS · FILTRES</span>
              <h2>Vue tactique<span className="welcome-mark">.</span></h2>
              <p>La vue tactique présente les trolls, monstres, trésors, lieux et champignons du voisinage.</p>
              <ul>
                <li>La légende identifie les catégories de présences ; les coordonnées X et Y repèrent les cases et N indique leur niveau.</li>
                <li>Réglez le rayon horizontal en cases et la plage de profondeur N dans <strong>Filtres de la vue</strong>. Réinitialisez les filtres pour revenir aux valeurs initiales.</li>
                <li>Recherchez les monstres par numéro, nom, famille ou plage de niveaux ; recherchez les trolls par numéro, nom ou guilde. Sélectionner un résultat centre la carte sur sa case.</li>
                <li>Faites glisser la carte pour explorer les alentours. Survolez ou parcourez une case au clavier pour afficher ses détails ; cliquez pour les épingler.</li>
                <li>Une case peut contenir plusieurs éléments à des niveaux N différents. Le panneau de détails les regroupe par niveau ; le bouton <strong>Recentrer</strong> ramène la carte à son centre initial.</li>
                <li>Les relations allié ou ennemi connues sont indiquées dans la légende et les détails des trolls concernés.</li>
              </ul>
              <p>Le bouton <strong>Actualiser la vue</strong> récupère une nouvelle vue depuis MountyHall et affiche sa date de mise à jour. Son contenu dépend des autorisations accordées au mot de passe restreint et du moment de la récupération.</p>
            </section>

            <section id="groupes">
              <span className="eyebrow">COMMUNAUTÉ · PARTAGE DE PROFILS</span>
              <h2>Groupes d&apos;accès<span className="welcome-mark">.</span></h2>
              <p>Depuis <strong>Groupes</strong>, créez un groupe ou rejoignez-en un avec son code d&apos;invitation.</p>
              <dl className="help-role-list">
                <div><dt>Membre</dt><dd>Consulte les profils partagés du groupe.</dd></div>
                <div><dt>Administrateur</dt><dd>Gère les invitations, les membres et les groupes de chasse partagés.</dd></div>
                <div><dt>Propriétaire</dt><dd>Dispose de tous les droits d&apos;administration, peut renommer ou supprimer le groupe, changer les rôles et transférer la propriété.</dd></div>
              </dl>
              <p>Seuls les administrateurs et le propriétaire peuvent générer, consulter ou révoquer les invitations d&apos;un groupe. Depuis <strong>Groupes</strong>, ils peuvent copier le code ou le lien, ou révoquer une invitation à tout moment.</p>
              <p>Chaque invitation est valable 24 heures et reste utilisable par plusieurs personnes jusqu&apos;à son expiration ou sa révocation. Elle n&apos;est pas consommée après la première utilisation. Une personne déjà membre du groupe peut l&apos;utiliser à nouveau sans être ajoutée une seconde fois.</p>
              <p>Vous pouvez saisir directement un code d&apos;invitation dans le champ <strong>Rejoindre un groupe</strong>. Vous pouvez aussi ouvrir un lien d&apos;invitation : si vous n&apos;êtes pas connecté, vous êtes redirigé vers la connexion puis revenu automatiquement sur l&apos;invitation ; une fois connecté, votre accès est activé automatiquement et une confirmation s&apos;affiche.</p>
              <p>Après avoir rejoint le groupe, vous pouvez consulter les profils partagés concernés. Un code ou un lien expiré, révoqué ou incorrect indique que l&apos;invitation est invalide.</p>
              <p>Retirer un membre ou supprimer un groupe met immédiatement fin à son accès aux profils concernés.</p>
            </section>

            <section id="partages">
              <span className="eyebrow">PROFILS · CONSULTATION · ACTUALISATION</span>
              <h2>Profils partagés<span className="welcome-mark">.</span></h2>
              <p>Depuis <strong>Partages</strong>, filtrez les trolls par groupe d&apos;accès ou de chasse, numéro, race ou disponibilité estimée selon les points d&apos;action et la DLA.</p>
              <p>Chaque résultat indique le troll, sa race, son niveau, ses points de vie, sa position lorsqu&apos;elle est disponible, sa DLA, sa prochaine DLA estimée et sa date de mise à jour.</p>
              <p>Le détail du profil affiche les états actifs et les actions programmées à côté des informations de santé, ainsi que les compteurs des scripts publics.</p>
              <p>Le détail partagé présente les caractéristiques, les bonus et malus actifs, les talents, les compétences, les sorts, les équipements et la vue tactique. Les boutons d&apos;actualisation des bonus/malus et de l&apos;équipement ciblent uniquement ces données. L&apos;actualisation du profil met séparément à jour les autres informations.</p>
              <p>Les compteurs d&apos;un troll partagé sont consultables si son propriétaire partage son profil avec l&apos;un de vos groupes. Seul le propriétaire du compte peut modifier ses limites.</p>
            </section>

            <section id="chasse">
              <span className="eyebrow">ORGANISATION · FILTRES RAPIDES</span>
              <h2>Groupes de chasse<span className="welcome-mark">.</span></h2>
              <p>Les groupes de chasse servent de filtres personnels ou partagés dans la page <strong>Partages</strong>. Ils sélectionnent une liste de trolls à afficher ensemble ; ils n&apos;accordent aucun nouvel accès aux profils et ne modifient pas les droits des groupes d&apos;accès.</p>
              <h3>Groupe partagé</h3>
              <p>Un administrateur ou un propriétaire peut créer un groupe associé à exactement un groupe d&apos;accès. Tous les membres de ce groupe d&apos;accès peuvent voir le groupe de chasse, mais seuls ses propriétaires et administrateurs peuvent le modifier ou le supprimer.</p>
              <p>Les trolls disponibles sont les membres du groupe d&apos;accès sélectionné qui partagent actuellement leur profil. Lorsqu&apos;un membre quitte le groupe d&apos;accès ou cesse de partager son profil, il cesse d&apos;être disponible dans ce groupe de chasse.</p>
              <h3>Groupe privé</h3>
              <p>Chaque utilisateur peut créer ses propres groupes à partir des profils déjà partagés avec lui. Ils ne sont visibles que par leur créateur et ne peuvent pas inclure son propre profil.</p>
              <p>Pour les deux types de groupes, utilisez <strong>Modifier</strong> pour changer le nom ou la sélection de trolls, puis <strong>Enregistrer</strong>. Vous pouvez aussi définir un groupe comme favori ou le supprimer si vous avez les droits nécessaires.</p>
              <p>Un utilisateur ne peut choisir qu&apos;un seul favori parmi l&apos;ensemble des groupes d&apos;accès, des groupes de chasse partagés et des groupes de chasse privés. Le favori sert de raccourci et ne donne pas davantage d&apos;accès aux profils.</p>
            </section>

            <section id="diplomatie">
              <span className="eyebrow">RELATIONS · ALLIANCES · CONFLITS</span>
              <h2>Diplomatie<span className="welcome-mark">.</span></h2>
              <p>La page <strong>Diplomatie</strong> présente les relations publiques des guildes auxquelles appartient le troll et vos relations personnelles allié ou ennemi.</p>
              <p>Choisissez Troll ou Guilde, saisissez son numéro et indiquez Allié ou Ennemi. Une relation déjà configurée peut être modifiée ou retirée.</p>
              <p>Les relations personnalisées sont privées : elles prévalent sur une relation publique de guilde pour la même cible, sans modifier la diplomatie officielle dans MountyHall.</p>
            </section>

            <section id="confidentialite">
              <span className="eyebrow">SÉCURITÉ · LIMITES · DONNÉES</span>
              <h2>Confidentialité<span className="welcome-mark">.</span></h2>
              <ul>
                <li>Ne communiquez ni votre mot de passe principal MountyHall ni votre mot de passe TrollIt.</li>
                <li>Ne partagez les codes d&apos;invitation qu&apos;avec les utilisateurs autorisés.</li>
                <li>La position d&apos;un troll partagé est visible uniquement par les membres des groupes auxquels son propriétaire a rendu le profil accessible.</li>
                <li>Les relations diplomatiques personnalisées restent privées.</li>
                <li>Les données visibles dépendent des profils récupérés, des groupes auxquels vous appartenez et des autorisations accordées par MountyHall.</li>
              </ul>
            </section>
          </article>
        </div>

        <footer className="dashboard-footer">Un outil communautaire indépendant pour les aventuriers de MountyHall.</footer>
      </main>
    </div>
  );
}
