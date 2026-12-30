require('esbuild').build({entryPoints:['entry.js'],bundle:true,minify:true,outfile:'vendor.js',platform:'browser',format:'iife',mainFields:['module','main'],alias:{os:'./shims/os.js',assert:'./shims/assert.js',util:'./shims/util.js'},define:{'process.env.NODE_ENV':'"production"'}}).then(()=>console.log('ok')).catch(e=>{console.error(e.message);process.exit(1)})

