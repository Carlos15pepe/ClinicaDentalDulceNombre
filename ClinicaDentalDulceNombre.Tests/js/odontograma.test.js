// Pruebas del modelo del editor (wwwroot/js/odontograma.js) con el ejecutor integrado de Node.
// Las lanza OdontogramaJsTests (xUnit), que pasa en CATALOGO_ODONTOGRAMA la ruta del catálogo
// generado por C# (OdontogramaDibujo.CatalogoEditorJson), para que JS y C# usen los mismos datos.
// A mano: CATALOGO_ODONTOGRAMA=<ruta> node --test ClinicaDentalDulceNombre.Tests/js/odontograma.test.js
'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const { crearModelo } = require(path.join(__dirname, '..', '..', 'wwwroot', 'js', 'odontograma.js'));

const rutaCatalogo = process.env.CATALOGO_ODONTOGRAMA;
if (!rutaCatalogo) throw new Error('Falta CATALOGO_ODONTOGRAMA (lo define OdontogramaJsTests)');
const catalogo = JSON.parse(fs.readFileSync(rutaCatalogo, 'utf8'));

const modelo = (marcas = [], denticion = 'P') => crearModelo(catalogo, marcas, denticion);
const marcas = (m) => JSON.parse(m.serializar());

test('el catálogo trae 52 dientes y 9 estados', () => {
    assert.equal(Object.keys(catalogo.dientes).length, 52);
    assert.equal(catalogo.estados.length, 9);
    assert.equal(catalogo.dientes['26'].caras.L, 'Palatina');
    assert.equal(catalogo.dientes['11'].caras.O, 'Incisal');
});

test('clic agrega una marca de cara y un segundo clic igual la quita', () => {
    const m = modelo();
    assert.equal(m.aplicar(16, 'O', 'OBTURACION', 'T').resultado, 'agregada');
    assert.deepEqual(marcas(m), [{ diente: 16, cara: 'O', estado: 'OBTURACION', situacion: 'T', nota: null }]);
    assert.equal(m.aplicar(16, 'O', 'OBTURACION', 'T').resultado, 'quitada');
    assert.deepEqual(marcas(m), []);
});

test('clic con otra situación cambia la marca en vez de duplicarla', () => {
    const m = modelo();
    m.aplicar(16, 'O', 'OBTURACION', 'T');
    assert.equal(m.aplicar(16, 'O', 'OBTURACION', 'P').resultado, 'cambiada');
    assert.deepEqual(marcas(m).map((x) => x.situacion), ['P']);
});

test('los estados con situación fija ignoran la situación elegida', () => {
    const m = modelo();
    m.aplicar(16, 'O', 'CARIES', 'T');
    m.aplicar(17, 'O', 'FRACTURA', 'T');
    m.aplicar(18, null, 'EXTRACCION_INDICADA', 'T');
    m.aplicar(48, null, 'AUSENTE', 'P');
    assert.deepEqual(marcas(m).map((x) => `${x.diente}${x.estado}${x.situacion}`),
        ['16CARIESP', '17FRACTURAP', '18EXTRACCION_INDICADAP', '48AUSENTET']);
});

test('los estados de diente completo no guardan la cara del clic', () => {
    const m = modelo();
    m.aplicar(21, 'V', 'CORONA', 'T');
    assert.deepEqual(marcas(m), [{ diente: 21, cara: null, estado: 'CORONA', situacion: 'T', nota: null }]);
});

test('caries y obturación pueden convivir en la misma cara; se pinta la que está por tratar', () => {
    const m = modelo();
    m.aplicar(16, 'O', 'OBTURACION', 'T');
    m.aplicar(16, 'O', 'CARIES', 'P');
    assert.equal(m.marcasDeCara(16, 'O').length, 2);
    assert.equal(m.principal(m.marcasDeCara(16, 'O')).estado, 'CARIES');
    assert.equal(m.tituloCara(16, 'O'), '16 · Oclusal: Caries (por tratar); Obturación (tratado/existente)');
});

test('ausente pide confirmación si el diente tiene marcas y luego las quita', () => {
    const m = modelo();
    m.aplicar(16, 'O', 'CARIES', 'P');
    m.aplicar(16, null, 'CORONA', 'T');
    const r = m.aplicar(16, null, 'AUSENTE', 'T', false);
    assert.equal(r.resultado, 'confirmar');
    assert.equal(marcas(m).length, 2, 'sin confirmar no cambia nada');
    assert.equal(m.aplicar(16, null, 'AUSENTE', 'T', true).resultado, 'agregada');
    assert.deepEqual(marcas(m).map((x) => x.estado), ['AUSENTE']);
});

test('un diente ausente rechaza otras marcas, incluido implante', () => {
    const m = modelo();
    m.aplicar(36, null, 'AUSENTE', 'T');
    assert.equal(m.aplicar(36, 'O', 'CARIES', 'P').resultado, 'rechazada');
    assert.equal(m.aplicar(36, null, 'IMPLANTE', 'T').resultado, 'rechazada');
    assert.match(m.aplicar(36, 'O', 'CARIES', 'P').mensaje, /ausente/);
    assert.equal(marcas(m).length, 1);
});

test('borrar quita primero las marcas de la cara y, si no hay, las del diente completo', () => {
    const m = modelo();
    m.aplicar(16, 'O', 'CARIES', 'P');
    m.aplicar(16, 'M', 'SELLANTE', 'T');
    m.aplicar(16, null, 'ENDODONCIA', 'T');
    m.aplicar(16, 'O', 'BORRAR', 'P');
    assert.deepEqual(marcas(m).map((x) => x.estado).sort(), ['ENDODONCIA', 'SELLANTE']);
    m.aplicar(16, 'D', 'BORRAR', 'P'); // la cara distal no tiene: borra lo del diente completo
    assert.deepEqual(marcas(m).map((x) => x.estado), ['SELLANTE']);
    assert.equal(m.aplicar(17, 'O', 'BORRAR', 'P').resultado, 'sin-cambio');
});

test('solo se marcan dientes de la dentición seleccionada', () => {
    const m = modelo([], 'P');
    assert.equal(m.aplicar(55, 'O', 'CARIES', 'P').resultado, 'rechazada');
    const t = modelo([], 'T');
    assert.equal(t.aplicar(16, 'O', 'CARIES', 'P').resultado, 'rechazada');
    assert.equal(t.aplicar(55, 'O', 'CARIES', 'P').resultado, 'agregada');
    const x = modelo([], 'M');
    assert.equal(x.aplicar(16, 'O', 'CARIES', 'P').resultado, 'agregada');
    assert.equal(x.aplicar(55, 'O', 'CARIES', 'P').resultado, 'agregada');
});

test('cambiar de dentición pide confirmación y quita las marcas que quedan fuera', () => {
    const m = modelo([], 'M');
    m.aplicar(16, 'O', 'CARIES', 'P');
    m.aplicar(55, 'O', 'CARIES', 'P');
    assert.equal(m.cambiarDenticion('P', false).resultado, 'confirmar');
    assert.equal(m.denticion(), 'M');
    assert.equal(m.cambiarDenticion('P', true).resultado, 'cambiada');
    assert.equal(m.denticion(), 'P');
    assert.deepEqual(marcas(m).map((x) => x.diente), [16]);
    assert.equal(m.cambiarDenticion('M', false).resultado, 'cambiada', 'si no se pierde nada no pregunta');
});

test('notas: se recortan al largo máximo y el texto vacío se guarda como null', () => {
    const m = modelo();
    m.aplicar(16, 'O', 'CARIES', 'P');
    const k = m.clave(m.marcas()[0]);
    m.cambiarNota(k, 'x'.repeat(catalogo.largoMaximoNota + 50));
    assert.equal(marcas(m)[0].nota.length, catalogo.largoMaximoNota);
    m.cambiarNota(k, '   ');
    assert.equal(marcas(m)[0].nota, null);
    m.cambiarNota(k, '  profunda ');
    assert.equal(marcas(m)[0].nota, 'profunda');
});

test('alternar situación no cambia los estados con situación fija', () => {
    const m = modelo();
    m.aplicar(16, 'O', 'CARIES', 'P');
    m.aplicar(21, null, 'CORONA', 'T');
    m.marcas().forEach((x) => m.alternarSituacion(m.clave(x)));
    assert.deepEqual(marcas(m).map((x) => `${x.estado}${x.situacion}`), ['CARIESP', 'CORONAP']);
});

test('quitar elimina solo la marca indicada', () => {
    const m = modelo();
    m.aplicar(16, 'O', 'CARIES', 'P');
    m.aplicar(16, 'M', 'CARIES', 'P');
    m.quitar(m.clave({ diente: 16, cara: 'O', estado: 'CARIES' }));
    assert.deepEqual(marcas(m).map((x) => x.cara), ['M']);
});

test('carga marcas iniciales (precarga) y las serializa ordenadas', () => {
    const m = modelo([
        { diente: 21, cara: null, estado: 'CORONA', situacion: 'T', nota: null },
        { diente: 16, cara: 'L', estado: 'CARIES', situacion: 'P', nota: 'x' },
        { diente: 16, cara: 'O', estado: 'CARIES', situacion: 'P', nota: null },
        { diente: 16, cara: null, estado: 'ENDODONCIA', situacion: 'T', nota: null },
    ]);
    assert.deepEqual(marcas(m).map((x) => `${x.diente}${x.cara ?? '-'}${x.estado}`),
        ['16-ENDODONCIA', '16OCARIES', '16LCARIES', '21-CORONA']);
});

test('herramienta desconocida o diente inexistente se rechazan', () => {
    const m = modelo();
    assert.equal(m.aplicar(16, 'O', 'NO_EXISTE', 'P').resultado, 'rechazada');
    assert.equal(m.aplicar(19, 'O', 'CARIES', 'P').resultado, 'rechazada');
    assert.equal(m.aplicar(16, 'X', 'CARIES', 'P').resultado, 'rechazada');
});
