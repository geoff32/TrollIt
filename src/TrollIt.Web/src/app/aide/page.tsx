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
              <p>Utilisez un mot de passe restreint dédié aux scripts publics, jamais votre mot de passe principal MountyHall. TrollIt vérifie les informations à l&apos;inscription avec le profil public du troll.</p>
              <p>En cas d&apos;oubli du mot de passe TrollIt, utilisez le lien <strong>Mot de passe oublié ?</strong> sur la page de connexion. Le numéro de troll et son mot de passe restreint MountyHall permettent de choisir un nouveau mot de passe TrollIt. Après vérification auprès de MountyHall, le mot de passe restreint fourni remplace également celui enregistré dans TrollIt.</p>
              <p>La connexion utilise le numéro du troll et le mot de passe TrollIt. Cliquez sur <strong>Quitter</strong> dans la barre supérieure pour fermer la session.</p>
            </section>

            <section id="tableau-de-bord">
              <span className="eyebrow">PROFIL · ACTUALISATION · COMPTEURS</span>
              <h2>Tableau de bord<span className="welcome-mark">.</span></h2>
              <p>La page d&apos;accueil affiche le nom, le numéro, la race, le niveau, la position, les points de vie, la fatigue, la date de dernière actualisation, les caractéristiques, les bonus et malus actifs, les talents, les compétences et les sorts du troll.</p>
              <p>La durée du tour tient compte des bonus/malus physiques et magiques, du poids et du malus de blessure. Celui-ci représente 250 minutes multipliées par la proportion de PV manquants. Cette durée permet d&apos;estimer la prochaine DLA.</p>
              <p>Le bouton d&apos;actualisation du profil récupère les données depuis les scripts publics MountyHall. L&apos;ancien profil reste disponible si la récupération échoue.</p>

              <h3>Bonus et malus</h3>
              <p>Dans la section <strong>Bonus et malus actifs</strong>, <strong>Actualiser les bonus/malus</strong> récupère uniquement cette liste via <code>SP_Bonusmalus.php</code>. Cette action ne rafraîchit pas les autres données du profil.</p>

              <h3>Équipement</h3>
              <p>Dans la section <strong>Équipement</strong>, <strong>Actualiser l&apos;équipement</strong> récupère uniquement les objets via <code>SP_Equipement.php</code>. Les objets portés sont mis en évidence et présentés par emplacement ; les autres objets sont regroupés par type. Chaque fiche indique la magie, la description, le poids en minutes et la solidité.</p>

              <h3>Appels aux scripts</h3>
              <p>Depuis <strong>Profil</strong>, vous pouvez consulter la consommation des dernières 24 heures et définir des limites inférieures aux maxima MountyHall : 24 appels dynamiques, 10 statiques et 4 appels au compteur <code>SP_Appels</code>.</p>
              <p>La consommation est indiquée sous la forme « appels effectués / limite appliquée ». Chaque limite peut être réduite jusqu&apos;à zéro, mais pas relevée au-dessus du maximum officiel. Lorsqu&apos;une limite est atteinte, les nouveaux appels de la catégorie sont refusés jusqu&apos;à ce que des appels sortent de la fenêtre des dernières 24 heures.</p>
              <p>Les compteurs antérieurs à l&apos;activation du suivi horodaté ne permettent pas de reconstituer une fenêtre glissante : ils débutent à la mise en service de cette fonction. Consultez aussi la <a href="https://sp.mountyhall.com/" target="_blank" rel="noreferrer">documentation des scripts publics MountyHall</a>.</p>
            </section>

            <section id="vue-tactique">
              <span className="eyebrow">CARTE · ENVIRONS · FILTRES</span>
              <h2>Vue tactique<span className="welcome-mark">.</span></h2>
              <p>La vue tactique présente les trolls, monstres, trésors, lieux et champignons du voisinage.</p>
              <ul>
                <li>Déplacez la carte et modifiez son niveau de zoom.</li>
                <li>Ajustez le rayon horizontal et la profondeur affichée.</li>
                <li>Filtrez les monstres par nom, famille, numéro ou niveau.</li>
                <li>Recherchez les trolls par numéro, nom ou guilde.</li>
                <li>Affichez une case pour consulter ses éléments ou épingler ses détails.</li>
                <li>Consultez les relations diplomatiques alliées ou ennemies associées aux éléments.</li>
              </ul>
              <p>Le bouton d&apos;actualisation récupère une nouvelle vue depuis MountyHall. Son contenu dépend des autorisations accordées au mot de passe restreint et du moment de la récupération.</p>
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
              <p>Les administrateurs peuvent générer une invitation valable 24 heures. Le lien reste visible tant que l’invitation est valide et peut être révoqué à tout moment. En l’ouvrant, un utilisateur connecté rejoint directement le groupe et voit une confirmation ; sinon, il sera redirigé vers la connexion avant de rejoindre le groupe.</p>
              <p>Retirer un membre ou supprimer un groupe met immédiatement fin à son accès aux profils concernés.</p>
            </section>

            <section id="partages">
              <span className="eyebrow">PROFILS · CONSULTATION · ACTUALISATION</span>
              <h2>Profils partagés<span className="welcome-mark">.</span></h2>
              <p>Depuis <strong>Partages</strong>, filtrez les trolls par groupe d&apos;accès ou de chasse, numéro, race ou disponibilité estimée selon les points d&apos;action et la DLA.</p>
              <p>Chaque résultat indique le troll, sa race, son niveau, ses points de vie, sa position lorsqu&apos;elle est disponible, sa DLA, sa prochaine DLA estimée et sa date de mise à jour.</p>
              <p>Le détail partagé présente les caractéristiques, les bonus et malus actifs, les talents, les compétences, les sorts, les équipements et la vue tactique. Les boutons d&apos;actualisation des bonus/malus et de l&apos;équipement ciblent uniquement ces données. L&apos;actualisation du profil met séparément à jour les autres informations.</p>
              <p>Les compteurs d&apos;un troll partagé sont consultables si son propriétaire partage son profil avec l&apos;un de vos groupes. Seul le propriétaire du compte peut modifier ses limites.</p>
            </section>

            <section id="chasse">
              <span className="eyebrow">ORGANISATION · FILTRES RAPIDES</span>
              <h2>Groupes de chasse<span className="welcome-mark">.</span></h2>
              <p>Les groupes de chasse filtrent rapidement une liste de trolls ; ils n&apos;accordent aucun nouvel accès aux profils.</p>
              <h3>Groupe partagé</h3>
              <p>Un administrateur ou un propriétaire peut créer un groupe associé à un groupe d&apos;accès. Ses membres disponibles sont les trolls membres de ce groupe qui partagent leur profil.</p>
              <h3>Groupe privé</h3>
              <p>Chaque utilisateur peut créer ses propres groupes à partir des profils déjà partagés avec lui. Ils ne sont visibles que par leur créateur.</p>
              <p>Dans chaque groupe, vous pouvez modifier le nom, sélectionner les trolls inclus, définir le groupe comme favori ou le supprimer. Chaque utilisateur ne peut choisir qu&apos;un seul favori parmi les groupes d&apos;accès, les groupes de chasse partagés et les groupes de chasse privés.</p>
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
                <li>Les positions ne sont pas exposées aux membres des groupes de partage.</li>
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
