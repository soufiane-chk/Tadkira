// Sélecteurs de quantité (+ / -) sur la page d'un événement
document.addEventListener('click', function (e) {
    const bouton = e.target.closest('[data-qte]');
    if (!bouton) return;
    const champ = bouton.parentElement.querySelector('input');
    const max = parseInt(champ.max || '10', 10);
    let valeur = (parseInt(champ.value, 10) || 0) + parseInt(bouton.dataset.qte, 10);
    champ.value = Math.max(0, Math.min(max, valeur));
    champ.dispatchEvent(new Event('change', { bubbles: true }));
});

// Recalcul du total du panier
function majTotalPanier() {
    const lignes = document.querySelectorAll('[data-prix]');
    if (!lignes.length) return;
    let total = 0, nb = 0;
    lignes.forEach(function (champ) {
        const q = parseInt(champ.value, 10) || 0;
        total += q * parseFloat(champ.dataset.prix);
        const ligne = champ.closest('.ligne-type');
        if (ligne) ligne.classList.toggle('choisi', q > 0);
        nb += q;
    });
    const zoneTotal = document.getElementById('total-panier');
    const zoneNb = document.getElementById('nb-billets');
    const bouton = document.getElementById('btn-commander');
    if (zoneTotal) zoneTotal.textContent = total === 0 && nb > 0 ? 'Gratuit'
        : total.toLocaleString('fr-FR', { minimumFractionDigits: 0, maximumFractionDigits: 2 }) + ' MAD';
    if (zoneNb) zoneNb.textContent = nb;
    if (bouton) bouton.disabled = nb === 0;
}
document.addEventListener('change', function (e) { if (e.target.matches('[data-prix]')) majTotalPanier(); });
document.addEventListener('input', function (e) { if (e.target.matches('[data-prix]')) majTotalPanier(); });
document.addEventListener('DOMContentLoaded', majTotalPanier);

// Mise en forme du numéro de carte (groupes de 4 chiffres) et aperçu sur la carte
document.addEventListener('input', function (e) {
    if (e.target.id === 'NumeroCarte') {
        const chiffres = e.target.value.replace(/\D/g, '').slice(0, 16);
        e.target.value = chiffres.replace(/(.{4})/g, '$1 ').trim();
        const apercu = document.getElementById('apercu-numero');
        if (apercu) apercu.textContent = (chiffres + '•'.repeat(16 - chiffres.length)).replace(/(.{4})/g, '$1 ').trim();
    }
    if (e.target.id === 'Expiration') {
        let v = e.target.value.replace(/\D/g, '').slice(0, 4);
        if (v.length > 2) v = v.slice(0, 2) + '/' + v.slice(2);
        e.target.value = v;
        const apercu = document.getElementById('apercu-expiration');
        if (apercu) apercu.textContent = v || 'MM/AA';
    }
    if (e.target.id === 'NomParticipant') {
        const apercu = document.getElementById('apercu-nom');
        if (apercu) apercu.textContent = e.target.value.toUpperCase() || 'NOM';
    }
});

// Comptes de démonstration : clic pour remplir le formulaire de connexion
document.addEventListener('click', function (e) {
    const compte = e.target.closest('[data-compte]');
    if (!compte) return;
    document.getElementById('Email').value = compte.dataset.compte;
    document.getElementById('MotDePasse').focus();
});

// Confirmation avant les actions sensibles (formulaires avec data-confirmer)
document.addEventListener('submit', function (e) {
    const message = e.target.dataset.confirmer;
    if (message && !window.confirm(message)) e.preventDefault();
});
