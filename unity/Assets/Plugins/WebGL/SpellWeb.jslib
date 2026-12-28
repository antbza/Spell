// Ponte do Spell com o navegador (spec 003). Só existe no build WebGL.
mergeInto(LibraryManager.library, {
  // Guarda dados publicados pelo C# em window.spell (estado, dados, câmera), para a página e os testes.
  SpellPublicar: function (chave, json) {
    var k = UTF8ToString(chave), v = UTF8ToString(json);
    var s = (window.spell = window.spell || {});
    s._dados = s._dados || {};
    try { s._dados[k] = JSON.parse(v); } catch (e) { s._dados[k] = v; }
    if (s._aoPublicar) s._aoPublicar(k);
  },
  SpellVibrar: function (ms) {
    try { if (navigator.vibrate) navigator.vibrate(ms); } catch (e) { }
  },
  SpellPronto: function () {
    var s = (window.spell = window.spell || {});
    s.pronto = true;
    if (s._aoFicarPronto) s._aoFicarPronto();
  }
});
