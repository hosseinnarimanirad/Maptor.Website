// Home page video player: the list on the side switches the one video; without script the list items are links.
document.querySelectorAll('[data-player]').forEach(function (player) {
  var video = player.querySelector('video');
  var title = player.querySelector('[data-player-title]');
  var link = player.querySelector('[data-player-link]');
  var items = player.querySelectorAll('[data-video]');

  items.forEach(function (item) {
    item.addEventListener('click', function (e) {
      e.preventDefault();
      if (item.getAttribute('aria-current') === 'true') { video.play(); return; }
      items.forEach(function (other) { other.setAttribute('aria-current', 'false'); });
      item.setAttribute('aria-current', 'true');
      video.src = item.dataset.video + '#t=3';
      title.textContent = item.querySelector('strong').textContent;
      link.href = item.dataset.page;
      video.play().catch(function () { /* the browser may refuse autoplay; the controls remain */ });
    });
  });
});
