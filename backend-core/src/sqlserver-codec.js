// SQL Server's Prisma connector stores JSON values in nvarchar(max).
const jsonFields={question:['options','tokens','pairs','answer'],placementTestResult:['history','result'],aiEvaluationLog:['summary']};
const readableFields=new Set(Object.values(jsonFields).flat());
export function encodeSqlData(model,data){
  if(!data||typeof data!=='object')return data;
  const result={...data};
  for(const field of jsonFields[model]??[]){
    if(result[field]!==undefined&&result[field]!==null)result[field]=JSON.stringify(result[field]);
  }
  return result;
}
export function decodeSqlResult(value){
  if(value instanceof Date||value===null||typeof value!=='object')return value;
  if(Array.isArray(value))return value.map(decodeSqlResult);
  return Object.fromEntries(Object.entries(value).map(([key,item])=>[key,readableFields.has(key)&&typeof item==='string'?JSON.parse(item):decodeSqlResult(item)]));
}
export function wrapSqlServer(client){
  return new Proxy(client,{get(target,property){
    if(property==='$transaction')return (work,options)=>typeof work==='function'?target.$transaction(tx=>work(wrapSqlServer(tx)),options):target.$transaction(work,options);
    const member=Reflect.get(target,property);
    if(typeof property==='string'&&!property.startsWith('$')&&member&&typeof member==='object')return new Proxy(member,{get(delegate,operation){
      const method=delegate[operation];if(typeof method!=='function')return method;
      return async(args)=>{
        const input=args?{...args}:args;
        if(input)for(const part of ['data','create','update'])if(input[part])input[part]=encodeSqlData(property,input[part]);
        return decodeSqlResult(await method.call(delegate,input));
      };
    }});
    return typeof member==='function'?member.bind(target):member;
  }});
}
