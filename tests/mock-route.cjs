const fs=require('node:fs')
const entries=fs.readFileSync(__dirname+'/addresses-test.tsv','utf8').trim().split(/\r?\n/).map(row=>row.split('\t'))
require('node:http').createServer((req,res)=>{
    const {pathname,searchParams:q}=new URL(req.url,'http://localhost')
    res.setHeader('Content-Type','application/json')
    if(pathname==='/v1/geocode/search'){
        const results=entries.filter(([,name])=>name===q.get('text')).map(([pin,name])=>{
            const [lon,lat]=pin.split(',').map(Number)
            return {lon,lat,country_code:'vn',result_type:'amenity',name,formatted:name,
                housenumber:'331',street:'quốc lộ 1A'}
        })
        return res.end(JSON.stringify({results}))
    }
    if(pathname!=='/v1/routing'){res.writeHead(503);return res.end('{}')}
    const [shop,pin]=q.get('waypoints').split('|')
    const distance=shop===pin?0:pin==='10.843652,106.613268'?16000:3400
    res.end(JSON.stringify({features:[{properties:{distance,distance_units:'meters'}}]}))
}).listen(5898,'127.0.0.1')
