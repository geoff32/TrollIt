import type { Metadata } from "next";
import Link from "next/link";

export const metadata: Metadata = {
  title: "Après la migration — TrollIt",
  description: "Comment vous connecter à TrollIt après la migration depuis TacticalTool.",
};

export default function MigrationPage() {
  return (
    <main className="auth-layout">
      <section className="auth-aside">
        <Link className="brand" href="/">
          <img className="brand-icon" src="/icon.svg" alt="" width={34} height={34} />
          <span>Troll<span className="brand-light">It</span></span>
        </Link>
        <div className="aside-copy">
          <span className="eyebrow">INFORMATIONS · MIGRATION</span>
          <h1>Votre piste continue.</h1>
          <p>Vos accès ont changé avec le nouvel outil. Quelques étapes suffisent pour retrouver votre espace TrollIt.</p>
        </div>
        <div className="aside-footer"><span className="status-dot" /> Vos trolls vous attendent</div>
      </section>

      <section className="auth-main migration-main">
        <article className="migration-guide">
          <span className="eyebrow">BIENVENUE SUR TROLLIT</span>
          <h2>Première connexion après la migration<span className="welcome-mark">.</span></h2>
          <p className="muted">Votre compte a été créé à partir de votre compte TacticalTool. Suivez ces étapes pour définir votre nouveau mot de passe TrollIt.</p>

          <ol className="migration-steps">
            <li>
              <span className="migration-step-number">1</span>
              <div>
                <h3>Utilisez votre numéro de troll comme identifiant</h3>
                <p>Sur la page de connexion, saisissez le numéro du troll associé à votre ancien compte.</p>
              </div>
            </li>
            <li>
              <span className="migration-step-number">2</span>
              <div>
                <h3>Ouvrez « Mot de passe oublié ? »</h3>
                <p>Un mot de passe TrollIt provisoire a été créé automatiquement pendant la migration. Vous ne le connaissez pas : réinitialisez-le pour choisir le vôtre.</p>
              </div>
            </li>
            <li>
              <span className="migration-step-number">3</span>
              <div>
                <h3>Vérifiez votre troll et choisissez un mot de passe</h3>
                <p>Indiquez le numéro du troll, son mot de passe restreint MountyHall, puis définissez et confirmez un nouveau mot de passe TrollIt d’au moins 12 caractères.</p>
              </div>
            </li>
            <li>
              <span className="migration-step-number">4</span>
              <div>
                <h3>Connectez-vous à TrollIt</h3>
                <p>Revenez à la connexion avec votre numéro de troll et le nouveau mot de passe TrollIt que vous venez de choisir.</p>
              </div>
            </li>
          </ol>

          <aside className="migration-warning">
            <strong>Important</strong>
            <p>Le mot de passe restreint sert uniquement à vérifier votre identité auprès de MountyHall. Il est différent de votre mot de passe TrollIt. N’utilisez jamais votre mot de passe principal MountyHall.</p>
          </aside>

          <section className="migration-code-help" id="regenerer-code">
            <span className="eyebrow">MOT DE PASSE RESTREINT</span>
            <h3>En générer un nouveau</h3>
            <p>Si vous avez perdu votre code ou souhaitez le remplacer, connectez-vous à <strong>MountyHall</strong> avec votre mot de passe habituel. Ouvrez <strong>Options</strong>, puis <strong>Options Trõll</strong>, et sélectionnez <strong>Générer/Révoquer un code d’accès spécifique pour les applications externes</strong>.</p>
            <p>Copiez le nouveau code affiché. Revenez sur TrollIt, ouvrez <Link href="/mot-de-passe-oublie">Mot de passe oublié ?</Link>, saisissez ce code et choisissez votre nouveau mot de passe TrollIt. Cette vérification enregistre également le nouveau code restreint dans TrollIt.</p>
            <a href="https://sp.mountyhall.com/hashing.php" target="_blank" rel="noreferrer">Voir la procédure officielle de MountyHall ↗</a>
          </section>

          <div className="migration-actions">
            <Link className="primary-button" href="/mot-de-passe-oublie">
              Réinitialiser mon mot de passe <span aria-hidden="true">↗</span>
            </Link>
            <Link className="auth-switch" href="/connexion">Retour à la connexion</Link>
          </div>
          <aside className="migration-support">
            <strong>Besoin d’aide ?</strong>
            <p>La communauté peut vous accompagner sur le serveur Discord de TrollIt.</p>
            <a href="https://discord.gg/nQ9hGjg4bB" target="_blank" rel="noreferrer">Demander de l’aide sur Discord ↗</a>
          </aside>
        </article>
      </section>
    </main>
  );
}
