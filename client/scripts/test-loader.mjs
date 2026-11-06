import {registerHooks} from 'node:module';
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
import ts from 'typescript';
const root=fileURLToPath(new URL('../',import.meta.url));
registerHooks({
  resolve(specifier,context,next){
    let target;
    if(specifier.startsWith('@/')) target=path.join(root,'src',specifier.slice(2));
    else if(specifier.startsWith('.')&&context.parentURL?.startsWith('file:')) target=fileURLToPath(new URL(specifier,context.parentURL));
    if(target){for(const suffix of ['','.ts','.tsx']){const candidate=target+suffix;if(/\.tsx?$/.test(candidate)&&fs.existsSync(candidate))return {url:pathToFileURL(candidate).href,shortCircuit:true};}}
    return next(specifier,context);
  },
  load(url,context,next){
    if(url.startsWith('file:')&&/\.tsx?$/.test(url)){
      const source=fs.readFileSync(fileURLToPath(url),'utf8');
      return {format:'module',source:ts.transpileModule(source,{compilerOptions:{target:ts.ScriptTarget.ES2022,module:ts.ModuleKind.ESNext,jsx:ts.JsxEmit.ReactJSX}}).outputText,shortCircuit:true};
    }
    return next(url,context);
  }
});
