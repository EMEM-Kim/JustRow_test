mergeInto(LibraryManager.library, {
  RowNamePositions: function(ptr){if(window.rowNamePositions)window.rowNamePositions(JSON.parse(UTF8ToString(ptr)));},
  RowNetLocal: function () {return new URLSearchParams(location.search).get('play')==='local'?1:0;},
  RowNetCoop: function () { return new URLSearchParams(location.search).get('mode')==='coop'?1:0; },
  RowNetPlayers: function () {return new URLSearchParams(location.search).get('players')==='4'?4:2;},
  RowNetConnect: function (namePtr) {
    var receiver=UTF8ToString(namePtr),q=new URLSearchParams(location.search);
    if(q.get('play')==='local'){window.rowLocalConnect(function(m){SendMessage(receiver,'OnNetwork',JSON.stringify(m));});return;}
    var endpoint=window.ROWING_RELAY || ((location.protocol==='https:'?'wss://':'ws://')+location.host+'/rowing');
    var mode=q.get('mode')==='coop'?'coop':'pvp';
    var socket=new WebSocket(endpoint+'?room='+encodeURIComponent(q.get('room')||'demo')+'&players='+(q.get('players')==='4'?'4':'2')+'&mode='+mode+'&chapter='+encodeURIComponent(q.get('chapter')||'legacy'));
    window.rowSocket=socket;
    var deliver=function(m){SendMessage(receiver,'OnNetwork',JSON.stringify(m));};
    socket.onmessage=function(e){
      var m=JSON.parse(e.data);
      if(m.type==='pong'||m.type==='ack') m.ms=performance.now()-m.sent;
      if(m.type==='welcome')socket.send(JSON.stringify({type:'nickname',nickname:window.rowNickname||'플레이어'}));
      deliver(m);
      if(window.rowState)window.rowState(m);
    };
    socket.onclose=function(){clearInterval(window.rowPing);if(window.rowState)window.rowState({type:'disconnected'});deliver({type:'error',message:'Disconnected - reload to rejoin'});};
    socket.onerror=function(){deliver({type:'error',message:'WebSocket connection failed'});};
    socket.onopen=function(){window.rowPing=setInterval(function(){if(socket.readyState===1)socket.send(JSON.stringify({type:'ping',sent:performance.now()}));},1000);};
    window.rowCommand=function(m){if(socket.readyState===1){m.sent=performance.now();socket.send(JSON.stringify(m));}};
  },
  RowNetSend: function (ptr) {if(window.rowCommand)window.rowCommand(JSON.parse(UTF8ToString(ptr)));}
});
