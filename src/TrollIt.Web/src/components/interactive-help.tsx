"use client";

import { usePathname } from "next/navigation";
import { useEffect, useMemo, useRef, useState } from "react";

type HelpStep = {
  title: string;
  description: string;
  target: string;
  documentationUrl?: string;
};

const tacticalMapSteps: HelpStep[] = [
  {
    title: "Actualiser la vue",
    description: "Le bouton « Actualiser la vue » récupère les présences disponibles et affiche la date de récupération. Sur un profil partagé, la vue dépend des données et des accès du propriétaire.",
    target: ".troll-view-section .profile-section-meta",
  },
  {
    title: "Lire la carte",
    description: "La légende distingue trolls, monstres, trésors, lieux et champignons. Les repères des alliés et ennemis sont signalés lorsqu’une relation diplomatique est connue. Les coordonnées X et Y situent les cases ; N indique le niveau.",
    target: ".troll-view-legend",
  },
  {
    title: "Ajuster la zone affichée",
    description: "Ouvrez « Filtres de la vue » : le rayon règle l’étendue horizontale en cases autour de l’origine et les poignées de profondeur limitent les niveaux N. « Réinitialiser les filtres » rétablit les valeurs initiales.",
    target: ".troll-map-filters:not(.troll-map-search)",
  },
  {
    title: "Rechercher un monstre",
    description: "Quand la vue contient des monstres, filtrez par numéro, nom, famille ou plage de niveaux. Les résultats indiquent leurs coordonnées ; sélectionnez-en un pour centrer la carte sur sa case.",
    target: ".troll-map-monster-search",
  },
  {
    title: "Rechercher un troll",
    description: "Quand la vue contient des trolls, filtrez par numéro, nom ou guilde. Les résultats montrent aussi les coordonnées et la relation diplomatique connue ; sélectionnez un troll pour centrer la carte.",
    target: ".troll-map-troll-search",
  },
  {
    title: "Explorer la carte",
    description: "Faites glisser la carte pour déplacer la zone visible. Survolez ou parcourez au clavier une case pour en voir le contenu ; cliquez dessus pour épingler ses détails. « Recentrer » ramène la carte à son centre initial.",
    target: ".troll-map-plot",
  },
  {
    title: "Recentrer et lire les coordonnées",
    description: "Le panneau latéral indique le centre X/Y de la zone actuellement affichée et la plage de profondeur N. « Recentrer » ramène la carte à son centre initial.",
    target: ".troll-map-center",
  },
];

const helpByPage: Record<string, HelpStep[]> = {
  "/": [
    { title: "Votre espace", description: "Retrouvez ici les accès aux fonctions principales de TrollIt et les informations de votre compte.", target: ".welcome-row" },
    { title: "Votre profil MountyHall", description: "Consultez la situation de votre troll et actualisez le profil depuis les scripts publics.", target: ".troll-profile-card" },
    { title: "Données détaillées", description: "Les bonus/malus, l’équipement et les mouches peuvent être actualisés indépendamment du reste du profil.", target: ".profile-section" },
    ...tacticalMapSteps,
  ],
  "/groups": [
    { title: "Créer ou rejoindre", description: "Créez un groupe d’accès ou saisissez un code d’invitation valide 24 heures pour rejoindre un groupe.", target: ".group-actions" },
    { title: "Gérer les groupes", description: "Les membres consultent les profils partagés. Les administrateurs et propriétaires gèrent invitations et membres.", target: ".groups-list" },
    { title: "Groupes de chasse", description: "Ces filtres rassemblent des trolls déjà accessibles ; ils n’accordent aucun droit supplémentaire.", target: ".hunting-groups" },
  ],
  "/share": [
    { title: "Filtrer les profils", description: "Recherchez un troll et filtrez les profils selon vos groupes et les critères de disponibilité.", target: ".shared-troll-search-toggle-row" },
    { title: "Consulter un troll", description: "Chaque résultat résume la situation du troll. Ouvrez son nom pour consulter les détails partagés.", target: ".shared-troll-list" },
    { title: "Données partagées", description: "Les informations visibles dépendent des autorisations accordées par le propriétaire dans ses groupes.", target: ".groups-section" },
  ],
  "/diplomacy": [
    { title: "Relations personnelles", description: "Ajoutez une relation privée avec un troll ou une guilde. Elle prévaut sur la relation publique pour cette cible.", target: ".diplomacy-section" },
    { title: "Ajouter une relation", description: "Choisissez le type de cible, indiquez son numéro puis sélectionnez Allié ou Ennemi.", target: ".diplomacy-form" },
    { title: "Diplomatie des guildes", description: "Les relations publiques de vos guildes sont consultables ici, mais se modifient dans MountyHall.", target: ".diplomacy-table-wrap" },
  ],
  "/profil": [
    { title: "Compteurs d’appels", description: "Consultez les appels aux scripts publics effectués sur les dernières 24 heures.", target: ".script-call-usage" },
    { title: "Définir des limites", description: "Vous pouvez réduire les plafonds par catégorie, sans dépasser les maxima MountyHall : 24 dynamiques, 10 statiques et 4 appels SP_Appels.", target: ".script-call-limits-form" },
    { title: "Modifier le mot de passe TrollIt", description: "Saisissez le mot de passe TrollIt actuel, puis le nouveau (12 caractères minimum) et confirmez-le. Le mot de passe restreint MountyHall n’est pas modifié.", target: ".account-security" },
    { title: "Mettre à jour le mot de passe restreint", description: "Générez un nouveau code dans MountyHall (Options, Options Trõll). TrollIt le vérifie auprès de MountyHall avant de l’enregistrer à la place de l’ancien.", target: ".account-security" },
  ],
  "/aide": [
    { title: "Sommaire", description: "Accédez directement aux explications sur les fonctions principales de TrollIt.", target: ".help-nav" },
    { title: "Guide détaillé", description: "Retrouvez ici les règles de compte, de partage, de groupes de chasse, de diplomatie et de confidentialité.", target: ".help-content" },
  ],
  "/connexion": [
    { title: "Se connecter", description: "Utilisez le numéro de votre troll et votre mot de passe TrollIt. N’utilisez pas votre mot de passe principal MountyHall.", target: ".auth-form" },
    { title: "Besoin d’aide ?", description: "Vous pouvez réinitialiser votre mot de passe TrollIt ou créer un compte depuis les liens sous le formulaire.", target: ".auth-switch" },
  ],
  "/migration": [
    { title: "La connexion a changé", description: "Utilisez votre numéro de troll comme identifiant. Après la migration, réinitialisez votre mot de passe TrollIt avant de vous connecter.", target: ".migration-steps" },
    {
      title: "Régénérer le mot de passe restreint",
      description: "Connectez-vous à MountyHall avec votre mot de passe habituel. Ouvrez « Options », puis « Options Trõll », et sélectionnez « Générer/Révoquer un code d’accès spécifique pour les applications externes ». Copiez le nouveau code, puis utilisez-le dans « Mot de passe oublié ? » sur TrollIt : la réinitialisation mettra à jour le code enregistré.",
      target: ".migration-code-help",
      documentationUrl: "https://sp.mountyhall.com/hashing.php",
    },
    { title: "Réinitialiser et se faire aider", description: "Avec le nouveau code restreint, définissez un mot de passe TrollIt d’au moins 12 caractères. Si vous rencontrez un problème, le lien Discord de support est disponible en bas de cette page.", target: ".migration-actions" },
  ],
  "/inscription": [
    { title: "Créer un compte", description: "Renseignez le numéro du troll, son mot de passe restreint MountyHall et un mot de passe TrollIt distinct.", target: ".auth-form" },
    {
      title: "Générer le mot de passe restreint",
      description: "Connectez-vous à MountyHall, ouvrez « Options », puis « Options Trõll », et choisissez « Générer/Révoquer un code d’accès spécifique pour les applications externes ». MountyHall génère alors un code réservé aux scripts publics.",
      target: 'input[name="restrictedPassword"]',
      documentationUrl: "https://sp.mountyhall.com/hashing.php",
    },
    { title: "Saisir le code généré", description: "Copiez le code d’accès spécifique créé par MountyHall dans ce champ. N’utilisez jamais votre mot de passe principal MountyHall. Le mot de passe TrollIt, défini plus bas, est distinct.", target: 'input[name="restrictedPassword"]' },
  ],
  "/mot-de-passe-oublie": [
    { title: "Vérifier votre identité", description: "Le numéro du troll et son mot de passe restreint MountyHall permettent de choisir un nouveau mot de passe TrollIt.", target: ".auth-form" },
    {
      title: "Générer le mot de passe restreint",
      description: "Connectez-vous à MountyHall, ouvrez « Options », puis « Options Trõll », et choisissez « Générer/Révoquer un code d’accès spécifique pour les applications externes ». Saisissez le code généré ici pour vérifier que vous êtes propriétaire du troll.",
      target: 'input[name="restrictedPassword"]',
      documentationUrl: "https://sp.mountyhall.com/hashing.php",
    },
    { title: "Réinitialiser le mot de passe TrollIt", description: "Saisissez un nouveau mot de passe TrollIt (12 caractères minimum) et confirmez-le. Après validation, reconnectez-vous avec votre numéro de troll et ce nouveau mot de passe.", target: ".auth-form" },
  ],
  "/groups/invitation": [
    { title: "Invitation de groupe", description: "L’invitation est acceptée automatiquement après vérification. Vous pourrez ensuite consulter les profils partagés du groupe.", target: ".diplomacy-section" },
  ],
  "/trolls/": [
    { title: "Profil partagé", description: "Consultez les données auxquelles ce membre vous a donné accès dans l’un de vos groupes.", target: ".troll-profile-card" },
    { title: "Situation et actualisation", description: "Les états et la date de récupération décrivent les données disponibles ; l’actualisation du profil cible les données du troll.", target: ".profile-section-details" },
    ...tacticalMapSteps,
  ],
};

function getHelpSteps(pathname: string): HelpStep[] {
  if (pathname.startsWith("/trolls/")) return helpByPage["/trolls/"];
  return helpByPage[pathname] ?? [
    { title: "Aide sur cette page", description: "Consultez les informations affichées ici. Le centre d’aide détaille les fonctions de TrollIt.", target: "main" },
  ];
}

export default function InteractiveHelp() {
  const pathname = usePathname();
  const steps = useMemo(() => getHelpSteps(pathname), [pathname]);
  const [isOpen, setIsOpen] = useState(false);
  const [stepIndex, setStepIndex] = useState(0);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const openedDetailsRef = useRef(new Map<HTMLDetailsElement, boolean>());
  const step = steps[stepIndex];

  useEffect(() => {
    setStepIndex(0);
  }, [pathname]);

  useEffect(() => {
    if (!isOpen || !step) return;
    let target: Element | null = null;
    let observer: MutationObserver | null = null;
    const highlight = (element: Element) => {
      target?.classList.remove("interactive-help-highlight");
      target = element;
      let details = target.closest("details");
      while (details) {
        if (!details.open) {
          if (!openedDetailsRef.current.has(details)) {
            openedDetailsRef.current.set(details, false);
          }
          details.open = true;
        }
        details = details.parentElement?.closest("details") ?? null;
      }
      target.classList.add("interactive-help-highlight");
      target.scrollIntoView({ behavior: "smooth", block: "center" });
    };

    const matchingTarget = document.querySelector(step.target);
    if (matchingTarget) {
      highlight(matchingTarget);
    } else {
      const fallback = document.querySelector(".troll-view-section") ?? document.querySelector("main");
      if (fallback) highlight(fallback);
      observer = new MutationObserver(() => {
        const loadedTarget = document.querySelector(step.target);
        if (loadedTarget) {
          highlight(loadedTarget);
          observer?.disconnect();
        }
      });
      observer.observe(document.documentElement, { childList: true, subtree: true });
    }

    return () => {
      observer?.disconnect();
      target?.classList.remove("interactive-help-highlight");
    };
  }, [isOpen, pathname, step]);

  useEffect(() => {
    if (isOpen) return;
    for (const [details, wasOpen] of openedDetailsRef.current) {
      details.open = wasOpen;
    }
    openedDetailsRef.current.clear();
  }, [isOpen]);

  useEffect(() => {
    if (!isOpen) return;
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") closeHelp();
    }
    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, [isOpen]);

  function closeHelp() {
    setIsOpen(false);
    triggerRef.current?.focus();
  }

  return (
    <>
      <button
        ref={triggerRef}
        className="interactive-help-trigger"
        type="button"
        aria-haspopup="dialog"
        aria-expanded={isOpen}
        aria-label="Aide interactive"
        onClick={() => {
          setStepIndex(0);
          setIsOpen(true);
        }}
      >
        <span aria-hidden="true">?</span>
        <span className="interactive-help-label" aria-hidden="true">Aide interactive</span>
      </button>
      {isOpen && step && (
        <section className="interactive-help-card" role="dialog" aria-modal="false" aria-labelledby="interactive-help-title">
          <div className="interactive-help-card-heading">
            <span className="eyebrow">GUIDE · ÉTAPE {stepIndex + 1}/{steps.length}</span>
            <button type="button" className="interactive-help-close" onClick={closeHelp} aria-label="Fermer l’aide interactive">×</button>
          </div>
          <h2 id="interactive-help-title">{step.title}</h2>
          <p>{step.description}</p>
          {step.documentationUrl && (
            <a className="interactive-help-documentation" href={step.documentationUrl} target="_blank" rel="noreferrer">
              Consulter la documentation MountyHall
            </a>
          )}
          <div className="interactive-help-controls">
            <button type="button" onClick={() => setStepIndex((index) => Math.max(0, index - 1))} disabled={stepIndex === 0}>
              Précédent
            </button>
            {stepIndex < steps.length - 1 ? (
              <button type="button" className="interactive-help-next" onClick={() => setStepIndex((index) => Math.min(steps.length - 1, index + 1))}>
                Suivant
              </button>
            ) : (
              <button type="button" className="interactive-help-next" onClick={closeHelp}>Terminer</button>
            )}
          </div>
        </section>
      )}
    </>
  );
}
