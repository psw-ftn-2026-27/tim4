// Mirrors CodeMap.Application on the server, one to one.

export interface MethodDto {
  id: string;
  module: string;
  name: string;
  file: string | null;
  line: number | null;
}

export interface CallSiteDto {
  module: string;
  methodId: string;
  method: string;
  file: string | null;
  line: number;
}

export interface ContractImpactDto {
  module: string;
  contractMethod: string;
  causes: string[];
  callSites: CallSiteDto[];
}

export interface MethodImpactDto {
  method: MethodDto;
  impacts: ContractImpactDto[];
}

export interface ModuleLinkDto {
  from: string;
  to: string;
  callCount: number;
  methods: ContractMethodDto[];
}

export interface ContractMethodDto {
  id: string;
  name: string;
}

export interface ContractUsageDto {
  module: string;
  method: ContractMethodDto;
  callCount: number;
  callerModules: string[];
}

export interface ModuleMapDto {
  modules: string[];
  links: ModuleLinkDto[];
  mostUsed: ContractUsageDto[];
  unused: ContractUsageDto[];
  cycles: string[][];
}
