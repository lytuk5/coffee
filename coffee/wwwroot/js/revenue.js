(() => {
    const chart = document.querySelector('#rev-chart');
    const days = JSON.parse(chart.dataset.series);
    const menus = [...document.querySelectorAll('.rev-actions details')];
    const form = menus[0].querySelector('form');
    const tabs = [...document.querySelectorAll('.rev-tabs button')];
    const fmt = n => n.toLocaleString('vi-VN');
    const short = d => d.slice(8,10)+'/'+d.slice(5,7);
    document.addEventListener('click',e=>menus.forEach(m=>{if(!m.contains(e.target))m.open=false}));
    document.addEventListener('keydown',e=>{if(e.key==='Escape') menus.forEach(m=>m.open=false)});
    form.querySelectorAll('[data-days]').forEach(btn=>btn.onclick=()=>{
        const end = form.elements.to.max;
        const date = new Date(end+'T00:00:00Z');
        const n=Number(btn.dataset.days);
        date.setUTCDate(n ? date.getUTCDate()-n+1 : 1);
        form.elements.from.value=date.toISOString().slice(0,10);
        form.elements.to.value=end;
        form.requestSubmit();
    });
    form.onsubmit=e=>{
        const diff=(form.elements.to.valueAsNumber-form.elements.from.valueAsNumber)/86400000;
        if(diff<0 || diff>=366){
            e.preventDefault();
            const input=form.elements.to;
            input.setCustomValidity(diff<0?'Ngày kết thúc phải từ ngày bắt đầu trở đi.':'Vui lòng chọn tối đa 366 ngày.');
            input.reportValidity();
            input.setCustomValidity('');
        }
    };
    document.querySelector('#rev-print').onclick=()=>{menus[1].open=false;window.print()};
    let mode=0;
    function draw(){
        const groups=[];
        for(const day of days){
            const d=new Date(day.Date.slice(0,10)+'T00:00:00Z');
            const month=d.getUTCMonth()+1, year=d.getUTCFullYear();
            d.setUTCDate(d.getUTCDate()-(d.getUTCDay()+6)%7);
            const key=[day.Date,d.toISOString(),month+'/'+year,'Q'+Math.ceil(month/3)+'/'+year][mode];
            if(groups.at(-1)?.key!==key) groups.push({key,first:day.Date,cash:0,transfer:0,count:0});
            const g=groups.at(-1);
            g.last=day.Date;g.cash+=day.Cash;g.transfer+=day.Transfer;g.count+=day.Count;
        }
        const w=Math.max(chart.parentNode.clientWidth,groups.length*42+75,300),h=235;
        const max=Math.max(...groups.map(g=>g.cash+g.transfer));
        const step=Math.pow(10,Math.floor(Math.log10(Math.max(1,max/4))));
        const top=Math.ceil(Math.max(1,max/4)/step)*step*4;
        const dx=(w-76)/groups.length,b=Math.min(22,dx*.32);
        const y=v=>202-v/top*178;
        let svg='<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'" viewBox="0 0 '+w+' '+h+'" preserveAspectRatio="none" aria-label="Doanh thu theo kỳ">';
        for(let i=0;i<=4;i++){
            const v=i*top/4;
            const label=v>=1e9?fmt(v/1e9)+' tỷ':v>=1e6?fmt(v/1e6)+' tr':v>=1000?fmt(v/1000)+'k':fmt(v);
            svg+='<text x="51" y="'+(y(v)+4)+'" text-anchor="end">'+label+'</text><path d="M59 '+y(v)+'H'+(w-5)+'" stroke="#eee7df"/>';
        }
        let path='',dots='';
        groups.forEach((g,i)=>{
            const x=59+(i+.5)*dx,py=y(g.cash+g.transfer);
            path+=(i?'L':'M')+x+' '+py;
            dots+='<circle cx="'+x+'" cy="'+py+'" r="4" fill="#bd8050" stroke="white" stroke-width="1.5"/>';
            [g.cash,g.transfer].forEach((v,j)=>{
                svg+='<rect x="'+(x+(j?1:-b-1))+'" y="'+y(v)+'" width="'+b+'" height="'+(202-y(v))+'" rx="2" fill="'+(j?'#e6b974':'#996543')+'"/>';
            });
            svg+='<text x="'+x+'" y="224" text-anchor="middle">'+(mode<2?short(g.first):g.key)+'</text>';
        });
        svg+='<path d="'+path+'" fill="none" stroke="#bd8050" stroke-width="2"/>'+dots;
        const label=g=>short(g.first)+(g.first===g.last?'':' – '+short(g.last))+' · '+fmt(g.cash+g.transfer)+'đ · '+g.count+' đơn';
        groups.forEach((g,i)=>svg+='<rect x="'+(59+i*dx)+'" width="'+dx+'" height="206" tabindex="0" data-i="'+i+'" aria-label="'+label(g)+'" fill="transparent"/>');
        chart.style.width=w+'px';
        chart.innerHTML=svg+'</svg><output hidden></output>';
        const tip=chart.querySelector('output');
        chart.querySelectorAll('[data-i]').forEach(rect=>{
            const i=Number(rect.dataset.i),g=groups[i];
            rect.onfocus=rect.onpointerenter=rect.onclick=()=>{
                tip.hidden=false;
                tip.textContent=label(g)+'\nTiền mặt: '+fmt(g.cash)+'đ\nChuyển khoản: '+fmt(g.transfer)+'đ';
                tip.style.left=Math.min(w-tip.offsetWidth,Math.max(0,59+(i+.5)*dx-tip.offsetWidth/2))+'px';
                tip.style.top=Math.max(0,y(g.cash+g.transfer)-tip.offsetHeight-10)+'px';
            };
            rect.onblur=rect.onpointerleave=()=>tip.hidden=true;
        });
    }
    tabs.forEach((btn,i)=>btn.onclick=()=>{mode=i;tabs.forEach(b=>b.setAttribute('aria-pressed',String(b===btn)));draw()});
    new ResizeObserver(draw).observe(chart.parentNode);
    draw();
})();
