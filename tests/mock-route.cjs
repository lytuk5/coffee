require("node:http").createServer((req,res)=>{
  const [shop,pin]=req.url.split("?")[0].split("/").pop().split(";");
  const distance=shop===pin?0:pin==="106.613268,10.843652"?16000:3400;
  res.writeHead(200,{"Content-Type":"application/json"});
  res.end(JSON.stringify({code:"Ok",routes:[{distance}]}));
}).listen(5898,"127.0.0.1");
