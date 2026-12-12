# Rapport v3 (M0 + M5) — Synthèse des mises à jour

## Périmètre livré (backend)
- **M0** : gestion établissements/admins, import CSV + création unitaire de comptes, activation email (jeton 7 jours), renvoi invitation, login/logout (ACTIF uniquement + lockout), permissions/rôles, années académiques, référentiels, inscriptions, délégués.
- **M5** : publication de documents ciblés, consultation filtrée, téléchargement sécurisé, modification/suppression par auteur.

## Décisions v3 intégrées
- **Pas de création de compte par l’utilisateur** (pas de formulaire public). Les comptes sont créés/importés par l’administration.
- **P1 (mis à jour)** : importer/créer/renvoyer/activer.
  - Admin importe une liste (CSV) ou crée un compte unitaire.
  - Le système crée les comptes en `EN_ATTENTE_ACTIVATION`, génère un jeton d’activation (expiration 7 jours), envoie un email.
  - L’utilisateur active son compte en définissant son mot de passe => compte `ACTIF`.
  - L’admin peut renvoyer l’invitation.
- **P2-P3 remplacées** : l’ancien flux “demande de compte / validation publique” est remplacé par le flux admin (import/création) + activation email.
- **`DemandeCompte` -> `InvitationCompte` (conceptuel)** : le modèle implémenté ne conserve pas `DemandeCompte`; l’invitation est portée par les champs d’activation de `Utilisateur` (`JetonActivation`, `DateExpirationJeton`, `StatutCompte.EN_ATTENTE_ACTIVATION`, `DoitChangerMotDePasse`) + `LienParental` pour les parents.
- **Matrice 9.4 (permissions)** : seedée en base (`DbSeeder`) et appliquée via policies/claims (`permission`) côté API.

## Contrôle d’accès (P5)
- Authentification cookie Identity.
- Autorisation par permission (policy par code `M0.*` / `M5.*`).
- Cloisonnement par établissement (`etablissementId` claim + filtre).
- Super-admin limité aux actions plateforme (établissements/admins).

## Règles métier clés validées
- Seul un compte `ACTIF` peut se connecter (compteur d’échecs/lockout).
- Import CSV : validation ligne par ligne, rapport `créés/erreurs`.
- Activation : jeton valide + non expiré + définition mot de passe.
- Année académique : `CREEE -> OUVERTE -> CLOTUREE` (une seule ouverte/établissement).
- 1 inscription active (`EN_COURS`) par étudiant et par année.
- Délégué : désignation par RP, inscription active requise, 1 délégué actif/classe, retrait historisé.
- Babillard : 1..n documents + 1..n cibles, stockage sécurisé, consultation/téléchargement filtrés, modification/suppression auteur uniquement.

## Limites connues
- Ciblage babillard `ENSEIGNEMENT` non activé (module M1 non intégré).
- Ciblage `MATIERE` stocké/validé, mais visibilité “matière” non accordée par défaut sans lien étudiant-matière.
- Tests automatisés actuels : règles domaine + import (xUnit). Scénarios API validés par tests manuels HTTP.