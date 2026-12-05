// Genera secuencias pseudoaleatorias (reproducibles) de acciones del editor y escribe, por cada
// paso, la dentición y las marcas serializadas (una línea JSON por paso). OdontogramaJsTests las
// valida con OdontogramaHelper.Validar: el editor nunca debe producir algo que el servidor rechace.
// Uso: node odontograma.secuencias.js <catalogo.json> <pasos>
'use strict';

const fs = require('node:fs');
const path = require('node:path');
const { crearModelo } = require(path.join(__dirname, '..', '..', 'wwwroot', 'js', 'odontograma.js'));

const catalogo = JSON.parse(fs.readFileSync(process.argv[2], 'utf8'));
const pasos = Number(process.argv[3] || 2000);

// Generador congruencial lineal con semilla fija: mismas secuencias en cada ejecución
let semilla = 20261203;
const azar = (n) => { semilla = (semilla * 1103515245 + 12345) % 2147483648; return semilla % n; };
const elegir = (lista) => lista[azar(lista.length)];

const dientes = Object.keys(catalogo.dientes).map(Number);
const caras = ['O', 'M', 'D', 'V', 'L'];
const herramientas = catalogo.estados.map((e) => e.codigo).concat(['BORRAR']);
const denticiones = ['P', 'T', 'M'];

const salida = [];
for (const inicial of denticiones) {
    const m = crearModelo(catalogo, [], inicial);
    for (let i = 0; i < pasos; i++) {
        const accion = azar(20);
        if (accion === 0) {
            m.cambiarDenticion(elegir(denticiones), azar(2) === 0);
        } else if (accion === 1 && m.marcas().length > 0) {
            m.alternarSituacion(m.clave(elegir(m.marcas())));
        } else if (accion === 2 && m.marcas().length > 0) {
            m.cambiarNota(m.clave(elegir(m.marcas())), 'nota ' + 'x'.repeat(azar(260)));
        } else if (accion === 3 && m.marcas().length > 0) {
            m.quitar(m.clave(elegir(m.marcas())));
        } else {
            m.aplicar(elegir(dientes), elegir(caras), elegir(herramientas), elegir(['P', 'T']), azar(2) === 0);
        }
        salida.push(JSON.stringify({ denticion: m.denticion(), marcas: m.serializar() }));
    }
}
process.stdout.write(salida.join('\n'));
