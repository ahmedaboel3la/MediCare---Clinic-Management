// T25 – prescription form: add / remove medication rows and warn about the patient's allergies.
// Rows use "Items.Index" keys, so removing a row in the middle still binds correctly on the server.
(function () {
    'use strict';

    const form = document.querySelector('[data-rx-form]');
    if (!form) return;

    const rows = form.querySelector('[data-rx-rows]');
    let allergies = [];
    try { allergies = JSON.parse(form.dataset.allergies || '[]'); } catch (e) { allergies = []; }

    let nextKey = rows.querySelectorAll('[data-rx-row]').length;

    function renumber(row, key) {
        row.querySelector('input[name="Items.Index"]').value = key;
        row.querySelectorAll('[name^="Items["]').forEach(function (input) {
            input.name = input.name.replace(/^Items\[[^\]]+\]/, 'Items[' + key + ']');
            input.id = input.id.replace(/^Items_[^_]+__/, 'Items_' + key + '__');
        });
        row.querySelectorAll('label[for^="Items_"]').forEach(function (label) {
            label.htmlFor = label.htmlFor.replace(/^Items_[^_]+__/, 'Items_' + key + '__');
        });
    }

    function checkAllergy(input) {
        const warning = input.closest('.mc-field').querySelector('[data-rx-allergy]');
        const value = input.value.trim().toLowerCase();
        const hit = value && allergies.find(function (a) {
            const name = a.toLowerCase();
            return value.indexOf(name) !== -1 || name.indexOf(value) !== -1;
        });
        warning.textContent = hit ? mcT('Warning: patient is allergic to {0}.', hit) : '';
    }

    function wire(row) {
        row.querySelector('[data-rx-remove]').addEventListener('click', function () {
            if (rows.querySelectorAll('[data-rx-row]').length === 1) {
                row.querySelectorAll('input:not([type=hidden])').forEach(function (i) { i.value = ''; });
                row.querySelector('[data-rx-allergy]').textContent = '';
                return;
            }
            row.remove();
        });
        const med = row.querySelector('[data-rx-med]');
        med.addEventListener('input', function () { checkAllergy(med); });
        checkAllergy(med);
    }

    rows.querySelectorAll('[data-rx-row]').forEach(wire);

    form.querySelector('[data-rx-add]').addEventListener('click', function () {
        const template = rows.querySelector('[data-rx-row]');
        const row = template.cloneNode(true);
        row.querySelectorAll('input:not([type=hidden])').forEach(function (i) { i.value = ''; });
        row.querySelectorAll('.mc-field-error').forEach(function (e) { e.textContent = ''; });
        row.querySelectorAll('.input-validation-error').forEach(function (e) { e.classList.remove('input-validation-error'); });
        renumber(row, nextKey++);
        rows.appendChild(row);
        wire(row);
        row.querySelector('[data-rx-med]').focus();
    });
})();
